using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingTutorialHud : MonoBehaviour
    {
        private GameObject card;
        private TMP_Text title;
        private TMP_Text instructions;
        private Button replay;

        public Button SkipButton { get; private set; }

        public void Initialize(FishingGame game, UnityAction skip, UnityAction restart)
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 3000;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();
            card = new GameObject("Trip instruction", typeof(RectTransform), typeof(Image));
            RectTransform panel = (RectTransform)card.transform;
            panel.SetParent(transform, false);
            Place(panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(628f, 104f));
            Image background = card.GetComponent<Image>();
            background.sprite = game.Hud.BaitButton.image.sprite;
            background.type = game.Hud.BaitButton.image.type;
            background.color = new Color(0.07f, 0.21f, 0.25f, 0.97f);
            background.raycastTarget = false;
            title = MakeText(game, panel, "Step", 22f, new Color(1f, 0.84f, 0.49f), 13f, 30f);
            title.fontStyle = FontStyles.Bold;
            instructions = MakeText(game, panel, "Action", 20f, new Color(1f, 0.97f, 0.87f), 55f, 32f);
            SkipButton = MakeButton(game, panel, "跳过教程", skip, new Vector2(-16f, -10f));
            replay = MakeButton(game, transform, "重看教程", restart, new Vector2(-32f, -150f));
        }

        public void SetState(int index, bool inHarbor, bool hasTown, bool casting)
        {
            card.SetActive(index >= 0);
            replay.gameObject.SetActive(index < 0 && inHarbor);
            switch (index)
            {
                case 0:
                    title.text = "初次出海   1 / 3     去码头";
                    instructions.text = hasTown ? "点击右侧的「出海码头」，沿步道上船。" : "点击「抛竿出发」，将鱼钩放进海湾。";
                    break;
                case 1:
                    title.text = "初次出海   2 / 3     钓起一尾鱼";
                    instructions.text = casting ? "正在抛竿，等鱼钩落水。" : "把鼠标移到框里的小鱼上，按住左键直到鱼上钩。";
                    break;
                case 2:
                    title.text = "初次出海   3 / 3     带渔获回港";
                    instructions.text = "点击右下角的「收竿结算」，把这尾鱼卖成金币。";
                    break;
            }
        }

        private static TMP_Text MakeText(FishingGame game, Transform parent, string itemName, float size, Color color, float top, float height)
        {
            TMP_Text label = Instantiate(game.Hud.Wallet, parent);
            label.name = itemName;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            Place(label.rectTransform, Vector2.up, Vector2.up, new Vector2(21f, -top), new Vector2(590f, height));
            return label;
        }

        private static Button MakeButton(FishingGame game, Transform parent, string caption, UnityAction action, Vector2 offset)
        {
            Button template = game.Town != null ? game.Town.Hud.SoundButton : game.Hud.BaitButton;
            Button button = Instantiate(template, parent);
            button.name = caption;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
            button.interactable = true;
            Place((RectTransform)button.transform, Vector2.one, Vector2.one, offset, new Vector2(140f, 38f));
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            label.text = caption;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 offset, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
        }
    }
}
