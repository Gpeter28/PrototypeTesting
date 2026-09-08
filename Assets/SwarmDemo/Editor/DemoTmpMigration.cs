using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SwarmDemo.Editor
{
    public static class DemoTmpMigration
    {
        [MenuItem("Tools/Swarm Demo/Convert HUD to TMP")]
        public static void Migrate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new System.InvalidOperationException("Convert HUD to TMP in Edit mode.");
            }

            var font = DemoTmpFontAssets.Ensure();
            ConvertPrefab("Assets/SwarmDemo/Prefabs/UpgradeCard.prefab", font);
            ConvertPrefab("Assets/SwarmDemo/Prefabs/Hud.prefab", font);
            AssetDatabase.SaveAssets();
        }

        private static void ConvertPrefab(string path, TMP_FontAsset font)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (var old in root.GetComponentsInChildren<Text>(true))
                {
                    var target = old.gameObject;
                    string value = old.text;
                    int size = old.fontSize;
                    Color color = old.color;
                    bool raycast = old.raycastTarget;
                    bool centered = old.alignment == TextAnchor.MiddleCenter;
                    bool enabled = old.enabled;
                    Object.DestroyImmediate(old);
                    var text = target.AddComponent<TextMeshProUGUI>();
                    text.font = font;
                    text.text = value;
                    text.fontSize = size;
                    text.color = color;
                    text.raycastTarget = raycast;
                    text.alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft;
                    text.textWrappingMode = TextWrappingModes.Normal;
                    text.overflowMode = TextOverflowModes.Truncate;
                    text.enabled = enabled;
                }

                var hud = root.GetComponent<DemoHud>();
                if (hud)
                {
                    Bind(hud, "health", "Health");
                    Bind(hud, "timer", "Timer");
                    Bind(hud, "progress", "Progress");
                    Bind(hud, "experience", "Experience");
                    Bind(hud, "weapon", "Weapon summary");
                    Bind(hud, "sound", "Sound");
                    Bind(hud, "upgradeLevel", "Level");
                    var result = root.GetComponentsInChildren<Transform>(true).Single(item => item.name == "Result panel");
                    PrefabAuthoring.Set(hud, "resultTitle", result.Find("Title").GetComponent<TMP_Text>());
                    PrefabAuthoring.Set(hud, "resultStats", result.Find("Statistics").GetComponent<TMP_Text>());
                }

                var card = root.GetComponent<UpgradeCardView>();
                if (card)
                {
                    Bind(card, "title", "Title");
                    Bind(card, "description", "Description");
                    Bind(card, "rank", "Rank");
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Bind(Component target, string field, string child)
        {
            var text = target.GetComponentsInChildren<TMP_Text>(true).Single(item => item.name == child);
            PrefabAuthoring.Set(target, field, text);
        }
    }
}
