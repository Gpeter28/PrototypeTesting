using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SwarmDemo.Editor
{
    public static class SupportSceneBuilder
    {
        [MenuItem("Tools/Swarm Demo/Add Support Cards")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new System.InvalidOperationException("Add support cards in Edit mode.");
            }
            StageUtility.GoToMainStage();
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/SwarmDemo/Scenes/FissionDemo.unity")
            {
                throw new System.InvalidOperationException("Open FissionDemo first.");
            }
            var definitions = SupportUpgradeAssets.Ensure();
            var game = Object.FindAnyObjectByType<DemoGame>();
            game.upgrades = game.upgrades.Concat(definitions).GroupBy(item => item.kind).Select(group => group.First()).ToArray();
            if (!game.supportDirector)
            {
                var root = (GameObject)PrefabUtility.InstantiatePrefab(DirectorPrefab(definitions), scene);
                game.supportDirector = root.GetComponent<SupportDirector>();
            }
            Hud();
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

        private static void Hud()
        {
            const string path = "Assets/SwarmDemo/Prefabs/Hud.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var board = root.transform.Find("Layout 1280x720");
                if (!root.GetComponentInChildren<SupportHud>(true))
                {
                    var panel = UiPrefabAuthoring.Rect("Support UI", board, 0, 0, 1280, 720);
                    var hud = panel.gameObject.AddComponent<SupportHud>();
                    var font = DemoTmpFontAssets.Ensure();
                    var summary = UiPrefabAuthoring.Label("Support status", panel, font, "城防支援", 938, 107, 320, 62, 16);
                    summary.color = new Color(.89f, .87f, .70f);
                    var button = UiPrefabAuthoring.Button("Recruit support", panel, font, "F2 · 支援卡测试", 1032, 608, 216, 34);
                    button.GetComponent<Image>().color = new Color(.20f, .27f, .22f);
                    button.GetComponentInChildren<TMP_Text>().fontSize = 16;
                    PrefabAuthoring.Set(hud, "summary", summary);
                    PrefabAuthoring.Set(hud, "recruitButton", button);
                    summary.gameObject.SetActive(false);
                    button.gameObject.SetActive(false);
                }
                board.Find("Start panel/Instructions").GetComponent<TMP_Text>().text = "开局自带箭塔与步兵营地，友军自动协助作战。\n升级增建城防；按 F2 可快速测试支援强化卡。";
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
