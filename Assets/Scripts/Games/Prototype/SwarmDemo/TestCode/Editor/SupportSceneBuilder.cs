using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class SupportSceneBuilder
    {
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

        private static GameObject DirectorPrefab(UpgradeDefinition[] definitions)
        {
            var existing = PrefabAuthoring.Load("SupportDirector");
            if (existing)
            {
                return existing;
            }
            var root = new GameObject("SupportDirector");
            var director = root.AddComponent<SupportDirector>();
            Vector2[] positions =
            {
                new Vector2(-11.8f, 6.2f),
                new Vector2(-11.8f, -6.2f),
                new Vector2(-11.8f, 4.2f),
                new Vector2(-11.8f, -4.2f),
                new Vector2(-15.4f, 6.2f),
                new Vector2(-15.4f, -6.2f)
            };
            var towerSlots = new Transform[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                towerSlots[i] = Slot(root.transform, "Tower slot " + i, positions[i]);
            }
            var campSlots = new Transform[5];
            for (int i = 0; i < campSlots.Length; i++)
            {
                campSlots[i] = Slot(root.transform, "Camp slot " + i, new Vector2(-8.65f, -5.8f + i * 2.9f));
            }
            PrefabAuthoring.SetArray(director, "towerSlots", towerSlots);
            PrefabAuthoring.SetArray(director, "campSlots", campSlots);
            PrefabAuthoring.SetArray(director, "startingSupport", new UpgradeDefinition[]
            {
                definitions[0],
                definitions[3]
            });
            PrefabAuthoring.Set(director, "lightningPrefab", SupportPrefabBuilder.Lightning());
            return PrefabAuthoring.Save(root, "SupportDirector");
        }

        private static Transform Slot(Transform parent, string name, Vector2 position)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = position;
            return root;
        }
    }
}
