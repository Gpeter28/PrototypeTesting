using TMPro;
using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class FishingHudBuilder
    {
        private static TMP_FontAsset font;
        private static readonly Color Cream = FishingArtBuilder.ColorOf("F9EBD0");
        private static readonly Color Muted = FishingArtBuilder.ColorOf("A5C7C2");
        private static readonly Color Gold = FishingArtBuilder.ColorOf("F7CF7A");
        private static readonly Color Ink = FishingArtBuilder.ColorOf("163F49");

        public static void SetFont(TMP_FontAsset value)
        {
            font = value;
        }

        public static FishingHud Build(TMP_FontAsset chineseFont)
        {
            font = chineseFont;
            GameObject canvasObject = new GameObject("Fishing HUD", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 2f;
            canvas.sortingOrder = 1000;
            UnityEngine.UI.CanvasScaler scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            FishingHud hud = canvasObject.AddComponent<FishingHud>();
            RectTransform root = canvasObject.GetComponent<RectTransform>();
            hud.CanvasRoot = root;
            TMP_Text brand = Text(root, "潮汐钓场", 586f, 27f, 400f, 56f, 40f, Ink);
            brand.fontStyle = FontStyles.Bold;
            Text(root, "T I D E W A T E R   /   微光海湾", 590f, 83f, 410f, 26f, 15f, Ink);
            RectTransform wallet = Panel(root, "Wallet", 0f, 28f, 236f, 61f, Ink);
            RightAnchor(wallet, -32f, -28f);
            Text(wallet, "●", 18f, 12f, 30f, 36f, 24f, Gold);
            hud.Wallet = Text(wallet, "0 金币", 52f, 13f, 170f, 34f, 25f, Cream);
            hud.SoundButton = Button(root, "声音  开  [M]", 0f, 104f, 174f, 35f, new Color(0f, 0f, 0f, 0f), Ink, 16f, out TMP_Text soundLabel);
            RightAnchor(hud.SoundButton.GetComponent<RectTransform>(), -35f, -101f);
            hud.SoundLabel = soundLabel;
            BuildRun(root, hud);
            BuildMenu(root, hud);
            hud.Toast = Text(root, "", 0f, 0f, 700f, 44f, 20f, Gold);
            hud.Toast.alignment = TextAlignmentOptions.Center;
            hud.Toast.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            hud.Toast.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hud.Toast.rectTransform.pivot = new Vector2(0.5f, 0f);
            hud.Toast.rectTransform.anchoredPosition = new Vector2(0f, 77f);
            hud.Toast.gameObject.SetActive(false);
            hud.Popups = new FishingPopup[12];
            for (int i = 0; i < hud.Popups.Length; i++)
            {
                TMP_Text popupText = Text(root, "+8", 0f, 0f, 180f, 50f, 31f, Gold);
                popupText.alignment = TextAlignmentOptions.Center;
                popupText.fontStyle = FontStyles.Bold;
                popupText.rectTransform.anchorMin = Vector2.one * 0.5f;
                popupText.rectTransform.anchorMax = Vector2.one * 0.5f;
                popupText.rectTransform.pivot = Vector2.one * 0.5f;
                FishingPopup popup = popupText.gameObject.AddComponent<FishingPopup>();
                popup.Label = popupText;
                hud.Popups[i] = popup;
                popup.gameObject.SetActive(false);
            }
            return hud;
        }

        private static void BuildRun(RectTransform root, FishingHud hud)
        {
            RectTransform run = Full(root, "Fishing status");
            hud.RunRoot = run.gameObject;
            RectTransform energy = Panel(run, "Bait status", 32f, 202f, 344f, 137f, new Color(0.045f, 0.19f, 0.24f, 0.89f));
            hud.EnergyLabel = Text(energy, "鱼饵能量", 20f, 15f, 310f, 28f, 17f, Cream);
            UnityEngine.UI.Image track = Panel(energy, "Energy track", 20f, 53f, 303f, 8f, FishingArtBuilder.ColorOf("365C62")).GetComponent<UnityEngine.UI.Image>();
            hud.EnergyFill = Panel(track.rectTransform, "Energy fill", 0f, 0f, 303f, 8f, Gold).GetComponent<UnityEngine.UI.Image>();
            hud.EnergyFill.sprite = FishingArtBuilder.Square;
            hud.EnergyFill.type = UnityEngine.UI.Image.Type.Filled;
            hud.EnergyFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            hud.BaitLabel = Text(energy, "备用鱼饵 2 / 2", 20f, 82f, 177f, 30f, 18f, Muted);
            hud.BaitButton = Button(energy, "换饵 SPACE", 193f, 79f, 130f, 35f, FishingArtBuilder.ColorOf("345C62"), Cream, 16f, out TMP_Text unusedBait);
            RectTransform haul = Panel(run, "Current haul", 0f, 202f, 273f, 90f, new Color(0.045f, 0.19f, 0.24f, 0.89f));
            RightAnchor(haul, -32f, -202f);
            Text(haul, "本轮渔获  /  收竿时出售", 18f, 12f, 243f, 24f, 15f, Muted);
            hud.HaulLabel = Text(haul, "00 尾 / 0 金币", 18f, 40f, 243f, 36f, 25f, Gold);
            hud.DepthLabel = Text(run, "水深 00 m", 0f, 312f, 236f, 33f, 19f, Cream);
            RightAnchor(hud.DepthLabel.rectTransform, -33f, -309f);
            hud.DepthLabel.alignment = TextAlignmentOptions.Right;
            RectTransform footer = Panel(run, "Controls", 0f, 0f, 1600f, 72f, new Color(0.035f, 0.13f, 0.18f, 0.96f));
            footer.anchorMin = Vector2.zero;
            footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = Vector2.zero;
            footer.anchoredPosition = Vector2.zero;
            footer.sizeDelta = new Vector2(0f, 72f);
            hud.PromptLabel = Text(footer, "鼠标移动鱼钩 · 按住左键诱鱼", 33f, 22f, 1080f, 34f, 21f, Cream);
            hud.ReelButton = Button(footer, "收竿结算  [R]", 0f, 14f, 196f, 45f, Gold, Ink, 21f, out TMP_Text unusedReel);
            RightAnchor(hud.ReelButton.GetComponent<RectTransform>(), -32f, -14f);
            run.gameObject.SetActive(false);
        }

        private static void BuildMenu(RectTransform root, FishingHud hud)
        {
            RectTransform menu = Panel(root, "Harbor and workshop", 0f, 0f, 1420f, 582f, new Color(0.042f, 0.16f, 0.21f, 0.97f));
            menu.anchorMin = Vector2.one * 0.5f;
            menu.anchorMax = Vector2.one * 0.5f;
            menu.pivot = Vector2.one * 0.5f;
            menu.anchoredPosition = new Vector2(0f, -101f);
            hud.MenuRoot = menu.gameObject;
            Panel(menu, "Gold accent", 0f, 0f, 5f, 582f, Gold);
            hud.MenuEyebrow = Text(menu, "A LITTLE FURTHER, EVERY CAST", 38f, 26f, 588f, 26f, 14f, Muted);
            hud.MenuTitle = Text(menu, "潮起了，去钓鱼。", 38f, 64f, 590f, 68f, 46f, Cream);
            hud.MenuTitle.fontStyle = FontStyles.Bold;
            hud.MenuDescription = Text(menu, "", 41f, 142f, 565f, 68f, 20f, Muted);
            hud.CatchList = Text(menu, "", 41f, 237f, 572f, 198f, 20f, Cream);
            hud.CatchList.lineSpacing = 14f;
            hud.StartButton = Button(menu, "抛竿出发    →", 41f, 482f, 325f, 58f, Gold, Ink, 24f, out TMP_Text startLabel);
            hud.StartLabel = startLabel;
            Text(menu, "或按 SPACE", 385f, 498f, 195f, 30f, 17f, Muted);
            Panel(menu, "Column rule", 640f, 34f, 1f, 510f, FishingArtBuilder.ColorOf("30515A"));
            Text(menu, "码头工坊", 675f, 31f, 320f, 42f, 29f, Cream);
            Text(menu, "好装备，让下一竿更值得。", 675f, 81f, 640f, 27f, 17f, Muted);
            string[] names = new string[]
            {
                "节能鱼钩",
                "快速卷线器",
                "自动钓手",
                "扩散诱饵"
            };
            hud.UpgradeButtons = new UnityEngine.UI.Button[4];
            hud.UpgradeLevels = new TMP_Text[4];
            hud.UpgradeDescriptions = new TMP_Text[4];
            hud.UpgradeCosts = new TMP_Text[4];
            for (int i = 0; i < 4; i++)
            {
                float y = 133f + i * 100f;
                RectTransform row = Panel(menu, names[i], 675f, y, 710f, 87f, Color.clear);
                Text(row, "0" + (i + 1), 0f, 8f, 48f, 39f, 25f, Gold);
                Text(row, names[i], 60f, 3f, 260f, 36f, 24f, Cream);
                hud.UpgradeLevels[i] = Text(row, "LV. 00 / 08", 295f, 9f, 180f, 28f, 15f, Muted);
                hud.UpgradeDescriptions[i] = Text(row, "", 60f, 46f, 480f, 27f, 17f, Muted);
                hud.UpgradeButtons[i] = Button(row, "45 金币  +", 550f, 8f, 143f, 50f, Gold, Ink, 18f, out TMP_Text price);
                hud.UpgradeCosts[i] = price;
                Panel(row, "Rule", 60f, 85f, 633f, 1f, FishingArtBuilder.ColorOf("30515A"));
            }
            hud.CollectionLabel = Text(root, "", 0f, 0f, 1350f, 30f, 16f, Muted);
            hud.CollectionLabel.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            hud.CollectionLabel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hud.CollectionLabel.rectTransform.pivot = new Vector2(0.5f, 0f);
            hud.CollectionLabel.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            hud.CollectionLabel.alignment = TextAlignmentOptions.Center;
        }

        private static RectTransform Full(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        internal static RectTransform Panel(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Place(rect, x, y, width, height);
            UnityEngine.UI.Image image = item.GetComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        internal static TMP_Text Text(Transform parent, string value, float x, float y, float width, float height, float size, Color color)
        {
            GameObject item = new GameObject("Text · " + value, typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Place(rect, x, y, width, height);
            TMP_Text label = item.GetComponent<TMP_Text>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        internal static UnityEngine.UI.Button Button(Transform parent, string value, float x, float y, float width, float height, Color background, Color textColor, float size, out TMP_Text label)
        {
            RectTransform rect = Panel(parent, value, x, y, width, height, background);
            UnityEngine.UI.Image image = rect.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = true;
            UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            UnityEngine.UI.ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.92f, 0.75f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.43f, 0.55f, 0.53f, 0.72f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            // Space 属于换饵/抛竿快捷键，禁用导航避免同时触发旧的选中按钮。
            UnityEngine.UI.Navigation navigation = button.navigation;
            navigation.mode = UnityEngine.UI.Navigation.Mode.None;
            button.navigation = navigation;
            label = Text(rect, value, 0f, 0f, width, height, size, textColor);
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void RightAnchor(RectTransform rect, float x, float y)
        {
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(x, y);
        }
    }
}
