using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SwarmDemo.Editor
{
    public static class CitadelHudBuilder
    {
        private static readonly Color Gold = new Color(.84f, .68f, .35f);

        public static void Apply()
        {
            ThemeCard();
            const string path = "Assets/SwarmDemo/Prefabs/Hud.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var board = root.transform.Find("Layout 1280x720");
                Text(board, "Brand", "石誓城  /  城门守卫");
                Text(board, "Subtitle", "THE STONE OATH  ·  守城试炼");
                Text(board, "Controls", "WASD 移动   自动射弩   点击城门 / T 入城   ESC 暂停   M 静音   F1 强化组合");
                var ready = board.Find("Start panel");
                Text(ready, "Edition", "THE STONE OATH  /  第一夜");
                Text(ready, "Title", "石誓城");
                Text(ready, "Goal", "披上骑士的甲胄，守住城外的最后一道防线。");
                Text(ready, "Instructions", "移动躲避 · 自动射弩 · 拾取经验强化\n点击左侧城门，暂停战场并进入城镇。");
                Text(ready, "Tip", "坚持 3 分钟，等候援军。城镇可随时返回，当前战况会保留。");
                Text(ready.Find("Start button"), "Label", "出城迎敌  →  ENTER");
                Text(board.Find("Pause panel"), "Description", "战场已暂停。城门仍在身后。");
                Text(board.Find("Result panel"), "Description", "整备弩矢，再守一夜。");

                foreach (var image in root.GetComponentsInChildren<Image>(true))
                {
                    if (image.color.g > image.color.r * 1.8f && image.color.g > .5f)
                    {
                        image.color = Gold;
                    }
                    else if (image.name.EndsWith("panel") || image.name.EndsWith("bar"))
                    {
                        image.color = new Color(.09f, .105f, .095f, .93f);
                    }
                }
                foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    label.color = label.fontSize <= 15 ? new Color(.66f, .67f, .57f) : new Color(.93f, .90f, .78f);
                }
                if (!root.GetComponentInChildren<TownHud>(true))
                {
                    CreateTownUi(board);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void CreateTownUi(Transform parent)
        {
            var font = DemoTmpFontAssets.Ensure();
            var root = UiPrefabAuthoring.Rect("Citadel UI", parent, 0, 0, 1280, 720);
            var controller = root.gameObject.AddComponent<TownHud>();
            var hint = UiPrefabAuthoring.Rect("Gate hint", root, 0, 0, 256, 720);
            var label = UiPrefabAuthoring.Label("Gate action", hint, font, "入城休整", 28, 422, 200, 36, 23);
            label.color = Gold;
            label.alignment = TextAlignmentOptions.Center;
            var hintText = UiPrefabAuthoring.Label("Gate instruction", hint, font, "点击城门 / T\n战场暂停 · 保留战况", 18, 463, 220, 55, 14);
            hintText.alignment = TextAlignmentOptions.Center;
            hintText.color = new Color(.89f, .86f, .73f);
            var panel = UiPrefabAuthoring.Rect("Town panel", root, 0, 0, 1280, 720);
            UiPrefabAuthoring.Label("Town title", panel, font, "石誓城 · 内城", 64, 130, 700, 65, 44);
            UiPrefabAuthoring.Label("Town state", panel, font, "战场已暂停   /   城外的战况将原样保留", 68, 200, 850, 36, 18);
            var icon = UiPrefabAuthoring.Box("Training crest", panel, 584, 294, 112, 112, Gold);
            icon.sprite = PrefabAuthoring.Sprite("Diamond");
            UiPrefabAuthoring.Box("Training sword", icon.transform, 51, 21, 10, 70, new Color(.20f, .23f, .20f));
            UiPrefabAuthoring.Box("Training hilt", icon.transform, 32, 58, 48, 8, new Color(.20f, .23f, .20f));
            var title = UiPrefabAuthoring.Label("Training title", panel, font, "骑士营地", 440, 425, 400, 45, 28);
            title.alignment = TextAlignmentOptions.Center;
            var description = UiPrefabAuthoring.Label("Training placeholder", panel, font, "养成入口 · 筹备中", 440, 478, 400, 36, 18);
            description.alignment = TextAlignmentOptions.Center;
            var button = UiPrefabAuthoring.Button("Return to battle", panel, font, "返回城门外  →  ESC / T", 465, 554, 350, 58);
            button.GetComponent<Image>().color = new Color(.30f, .26f, .16f);
            button.transform.Find("Underline").GetComponent<Image>().color = Gold;
            PrefabAuthoring.Set(controller, "gateHint", hint.gameObject);
            PrefabAuthoring.Set(controller, "townPanel", panel.gameObject);
            PrefabAuthoring.Set(controller, "returnButton", button);
            hint.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
        }

        private static void ThemeCard()
        {
            const string path = "Assets/SwarmDemo/Prefabs/UpgradeCard.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.GetComponent<Image>().color = new Color(.12f, .15f, .12f);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Text(Transform parent, string name, string value)
        {
            parent.Find(name).GetComponent<TMP_Text>().text = value;
        }
    }
}
