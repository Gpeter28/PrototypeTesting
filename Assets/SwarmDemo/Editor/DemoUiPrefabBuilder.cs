using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SwarmDemo.Editor
{
    public static class DemoUiPrefabBuilder
    {
        public static GameObject Build()
        {
            var existing = PrefabAuthoring.Load("Hud");
            if (existing)
            {
                return existing;
            }
            TMP_FontAsset font = DemoTmpFontAssets.Ensure();
            var root = new GameObject("Hud", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.AddComponent<GraphicRaycaster>();
            var events = new GameObject("EventSystem");
            events.transform.SetParent(root.transform, false);
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var hud = root.AddComponent<DemoHud>();
            var board = UiPrefabAuthoring.Rect("Layout 1280x720", root.transform, 0, 0, 1280, 720);
            board.anchorMin = board.anchorMax = new Vector2(.5f, .5f);
            board.pivot = new Vector2(.5f, .5f);
            board.anchoredPosition = Vector2.zero;

            UiPrefabAuthoring.Box("Top bar", board, 0, 0, 1280, 92, new Color(.015f, .035f, .05f, .94f));
            UiPrefabAuthoring.Label("Brand", board, font, "裂变协议  /  FISSION", 30, 17, 310, 32);
            UiPrefabAuthoring.Label("Subtitle", board, font, "俯视角生存试验 · DEMO 01", 30, 51, 300, 24, 15, true);
            PrefabAuthoring.Set(hud, "health", UiPrefabAuthoring.Label("Health", board, font, "生命  100 / 100", 430, 17, 250, 32));
            UiPrefabAuthoring.Box("Health track", board, 432, 57, 180, 5, new Color(.15f, .22f, .25f));
            PrefabAuthoring.Set(hud, "healthFill", UiPrefabAuthoring.Fill("Health fill", board, 432, 57, 180, 5));
            PrefabAuthoring.Set(hud, "timer", UiPrefabAuthoring.Label("Timer", board, font, "03:00", 717, 5, 210, 72, 36));
            PrefabAuthoring.Set(hud, "progress", UiPrefabAuthoring.Label("Progress", board, font, "LV 01    击败 000", 967, 19, 280, 28));
            PrefabAuthoring.Set(hud, "experience", UiPrefabAuthoring.Label("Experience", board, font, "经验 0 / 8", 967, 52, 280, 24, 15, true));
            UiPrefabAuthoring.Box("Experience track", board, 0, 90, 1280, 3, new Color(.12f, .2f, .22f));
            PrefabAuthoring.Set(hud, "experienceFill", UiPrefabAuthoring.Fill("Experience fill", board, 0, 90, 1280, 3));
            UiPrefabAuthoring.Box("Bottom bar", board, 0, 652, 1280, 68, new Color(.015f, .035f, .05f, .94f));
            PrefabAuthoring.Set(hud, "weapon", UiPrefabAuthoring.Label("Weapon summary", board, font, "武器状态", 30, 660, 1090, 30));
            UiPrefabAuthoring.Label("Controls", board, font, "WASD / 方向键 移动     自动瞄准射击     ESC 暂停     M 静音     F1 体验强化组合", 30, 691, 1090, 24, 15, true);
            PrefabAuthoring.Set(hud, "sound", UiPrefabAuthoring.Label("Sound", board, font, "声音：开", 1120, 677, 150, 26, 15, true));

            var ready = Panel("Start panel", board);
            PrefabAuthoring.Set(hud, "readyPanel", ready.gameObject);
            UiPrefabAuthoring.Label("Edition", ready, font, "SURVIVAL PROTOCOL  /  001", 210, 68, 700, 28, 15, true);
            UiPrefabAuthoring.Label("Title", ready, font, "裂变协议", 205, 118, 880, 85, 64);
            UiPrefabAuthoring.Label("Goal", ready, font, "在持续涌来的敌群中，生存 3 分钟。", 210, 213, 850, 55);
            UiPrefabAuthoring.Label("Instructions", ready, font, "移动躲避 · 自动开火 · 拾取青色经验\n升级选择强化，让每一发子弹发生变化。", 210, 266, 850, 60, 15, true);
            PrefabAuthoring.Set(hud, "startButton", UiPrefabAuthoring.Button("Start button", ready, font, "开始生存  →  ENTER", 210, 363));
            UiPrefabAuthoring.Label("Tip", ready, font, "想先看组合效果？开局后按 F1：三发散射 + 穿透 2 + 命中分裂。", 210, 450, 860, 28, 15, true);

            var upgrade = Panel("Upgrade panel", board);
            PrefabAuthoring.Set(hud, "upgradePanel", upgrade.gameObject);
            UiPrefabAuthoring.Label("Title", upgrade, font, "选择强化", 100, 39, 800, 65, 44);
            PrefabAuthoring.Set(hud, "upgradeLevel", UiPrefabAuthoring.Label("Level", upgrade, font, "LEVEL 02 / 三选一", 103, 106, 1050, 30, 15, true));
            var cardPrefab = Card(font);
            var cards = new UpgradeCardView[3];
            for (int i = 0; i < cards.Length; i++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(cardPrefab, upgrade);
                var rect = instance.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(100 + i * 365, -172);
                cards[i] = instance.GetComponent<UpgradeCardView>();
            }
            PrefabAuthoring.SetArray(hud, "cards", cards);

            var pause = Panel("Pause panel", board);
            PrefabAuthoring.Set(hud, "pausePanel", pause.gameObject);
            UiPrefabAuthoring.Label("Title", pause, font, "已暂停", 230, 146, 850, 70, 44);
            UiPrefabAuthoring.Label("Description", pause, font, "喘口气，再回到战场。", 233, 234, 850, 40);
            PrefabAuthoring.Set(hud, "resumeButton", UiPrefabAuthoring.Button("Resume button", pause, font, "继续  /  ESC", 233, 317));

            var result = Panel("Result panel", board);
            PrefabAuthoring.Set(hud, "resultPanel", result.gameObject);
            PrefabAuthoring.Set(hud, "resultTitle", UiPrefabAuthoring.Label("Title", result, font, "本局结束", 230, 114, 850, 70, 44));
            PrefabAuthoring.Set(hud, "resultStats", UiPrefabAuthoring.Label("Statistics", result, font, "存活 0 秒    击败 0    等级 1", 233, 216, 850, 50));
            UiPrefabAuthoring.Label("Description", result, font, "换一种强化组合，再试一次。", 233, 278, 850, 45, 15, true);
            PrefabAuthoring.Set(hud, "restartButton", UiPrefabAuthoring.Button("Restart button", result, font, "重新开始  /  R", 233, 353));
            upgrade.gameObject.SetActive(false);
            pause.gameObject.SetActive(false);
            result.gameObject.SetActive(false);
            return PrefabAuthoring.Save(root, "Hud");
        }

        private static RectTransform Panel(string name, Transform parent)
        {
            var image = UiPrefabAuthoring.Box(name, parent, 0, 94, 1280, 558, new Color(.015f, .035f, .05f, .94f));
            image.raycastTarget = true;
            return image.rectTransform;
        }

        private static GameObject Card(TMP_FontAsset font)
        {
            var existing = PrefabAuthoring.Load("UpgradeCard");
            if (existing)
            {
                return existing;
            }
            var rect = UiPrefabAuthoring.Rect("UpgradeCard", null, 0, 0, 345, 290);
            var background = rect.gameObject.AddComponent<Image>();
            background.color = new Color(.025f, .065f, .085f, 1);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var card = rect.gameObject.AddComponent<UpgradeCardView>();
            PrefabAuthoring.Set(card, "button", button);
            PrefabAuthoring.Set(card, "accent", UiPrefabAuthoring.Box("Accent", rect, 0, 0, 345, 3, DemoVisuals.Cyan));
            PrefabAuthoring.Set(card, "title", UiPrefabAuthoring.Label("Title", rect, font, "01 / 强化名称", 22, 23, 255, 45));
            PrefabAuthoring.Set(card, "description", UiPrefabAuthoring.Label("Description", rect, font, "强化说明来自 UpgradeDefinition", 22, 88, 293, 130, 18));
            PrefabAuthoring.Set(card, "rank", UiPrefabAuthoring.Label("Rank", rect, font, "强化等级 0 → 1", 22, 220, 293, 35, 15, true));
            var icon = UiPrefabAuthoring.Box("Icon", rect, 297, 24, 24, 24, DemoVisuals.Cyan);
            icon.sprite = PrefabAuthoring.Sprite("Diamond");
            icon.preserveAspect = true;
            PrefabAuthoring.Set(card, "icon", icon);
            return PrefabAuthoring.Save(rect.gameObject, "UpgradeCard");
        }
    }
}
