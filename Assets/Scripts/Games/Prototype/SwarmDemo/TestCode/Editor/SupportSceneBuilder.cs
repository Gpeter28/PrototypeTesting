using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class SupportSceneBuilder
    {
        private const float CityScale = .6f;

        [MenuItem("Tools/Swarm Demo/Add Support Cards")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new global::System.InvalidOperationException("Add support cards in Edit mode.");
            }
            StageUtility.GoToMainStage();
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/FissionDemo.unity")
            {
                throw new global::System.InvalidOperationException("Open FissionDemo first.");
            }
            var definitions = SupportUpgradeAssets.Ensure();
            var game = Object.FindAnyObjectByType<DemoGame>();
            game.upgrades = game.upgrades.Concat(definitions).GroupBy(item => item.kind).Select(group => group.First()).ToArray();
            if (!game.supportDirector)
            {
                var root = (GameObject)PrefabUtility.InstantiatePrefab(DirectorPrefab(definitions), scene);
                game.supportDirector = root.GetComponent<SupportDirector>();
            }
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Swarm Demo/Apply Garrison Layout")]
        public static void ApplyGarrisonLayout()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new global::System.InvalidOperationException("Apply the garrison layout in Edit mode.");
            }
            var definitions = SupportUpgradeAssets.Ensure();
            string path = AssetDatabase.GetAssetPath(DirectorPrefab(definitions));
            using (var editing = new PrefabUtility.EditPrefabContentsScope(path))
            {
                ConfigureLayout(editing.prefabContentsRoot.GetComponent<SupportDirector>(), definitions);
            }
            foreach (var definition in definitions)
            {
                int capacity = CampCapacityFor(definition.kind);
                if (capacity > 0)
                {
                    definition.maxRank = capacity;
                    definition.displayName = GarrisonWording(definition.displayName);
                    definition.description = GarrisonWording(definition.description);
                    EditorUtility.SetDirty(definition);
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static string GarrisonWording(string text)
        {
            if (!string.IsNullOrEmpty(text) && text.StartsWith("增建", global::System.StringComparison.Ordinal))
            {
                return "启用" + text.Substring(2);
            }
            return text;
        }

        private static GameObject DirectorPrefab(UpgradeDefinition[] definitions)
        {
            var existing = PrefabAuthoring.Load("SupportDirector");
            if (existing)
            {
                return existing;
            }
            var root = new GameObject("SupportDirector");
            var director = root.AddComponent<SupportDirector>();
            ConfigureLayout(director, definitions);
            PrefabAuthoring.SetArray(director, "startingSupport", new UpgradeDefinition[]
            {
                definitions[0],
                definitions[3]
            });
            PrefabAuthoring.Set(director, "lightningPrefab", SupportPrefabBuilder.Lightning());
            return PrefabAuthoring.Save(root, "SupportDirector");
        }

        private static readonly UpgradeKind[] CampRoles =
        {
            UpgradeKind.InfantryCamp, UpgradeKind.ArcherCamp,
            UpgradeKind.InfantryCamp, UpgradeKind.GeneralCamp,
            UpgradeKind.ArcherCamp, UpgradeKind.InfantryCamp,
            UpgradeKind.ArcherCamp, UpgradeKind.InfantryCamp
        };

        internal static int CampCapacityFor(UpgradeKind role)
        {
            return CampRoles.Count(kind => kind == role);
        }

        private static void ConfigureLayout(SupportDirector director, UpgradeDefinition[] definitions)
        {
            Vector2[] wallPositions =
            {
                new Vector2(-13.844f, 4.687f), new Vector2(-15.481f, -5.515f),
                new Vector2(-16.502f, 3.411f), new Vector2(-16.693f, -2.901f),
                new Vector2(-15.970f, 7.322f), new Vector2(-16.502f, 5.855f)
            };
            var towers = new Transform[wallPositions.Length];
            for (int i = 0; i < towers.Length; i++)
            {
                towers[i] = Slot(director.transform, "Tower slot " + i, wallPositions[i]);
            }

            Vector2[] campPositions =
            {
                new Vector2(-8.50f, -1.80f), new Vector2(-10.90f, 5.10f),
                new Vector2(-8.50f, 5.10f), new Vector2(-10.90f, 2.25f),
                new Vector2(-8.50f, 2.25f), new Vector2(-10.90f, -1.80f),
                new Vector2(-10.90f, -4.12f), new Vector2(-8.50f, -4.12f)
            };
            var camps = new Transform[campPositions.Length];
            for (int i = 0; i < camps.Length; i++)
            {
                camps[i] = Slot(director.transform, "Camp slot " + i, campPositions[i]);
            }
            var roster = CampRoles.Select(kind => definitions.First(item => item.kind == kind)).ToArray();
            PrefabAuthoring.SetArray(director, "towerSlots", towers);
            PrefabAuthoring.SetArray(director, "campSlots", camps);
            PrefabAuthoring.SetArray(director, "campRoster", roster);
            PrefabAuthoring.Set(director, "reserveCanvas", ReserveCanvas());
        }

        private static Material ReserveCanvas()
        {
            const string folder = "Assets/SwarmDemo/Art/Heraldry/";
            const string path = folder + "ReserveCanvas.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(folder + "ReserveCanvas.shader");
                if (!shader)
                {
                    throw new global::System.InvalidOperationException("The reserve tent shader is missing.");
                }
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static Transform Slot(Transform parent, string name, Vector2 position)
        {
            var slot = parent.Find(name);
            if (!slot)
            {
                slot = new GameObject(name).transform;
                slot.SetParent(parent, false);
            }
            slot.SetLocalPositionAndRotation(position, Quaternion.identity);
            slot.localScale = Vector3.one * CityScale;
            return slot;
        }
    }
}
