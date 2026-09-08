using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SwarmDemo.Editor
{
    public static class UiPrefabAuthoring
    {
        public static readonly Color Ink = new Color(.86f, .94f, .94f);
        public static readonly Color Muted = new Color(.46f, .61f, .65f);

        public static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var root = new GameObject(name, typeof(RectTransform));
            var rect = root.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static Image Box(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            var rect = Rect(name, parent, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, string value,
            float x, float y, float width, float height, int size = 20, bool subdued = false)
        {
            var rect = Rect(name, parent, x, y, width, height);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = subdued ? Muted : Ink;
            text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            return text;
        }

        public static Button Button(string name, Transform parent, TMP_FontAsset font, string value,
            float x, float y, float width = 350, float height = 60)
        {
            var image = Box(name, parent, x, y, width, height, new Color(.065f, .20f, .23f));
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(.7f, 1, 1);
            colors.pressedColor = new Color(.45f, .8f, .8f);
            button.colors = colors;
            var label = Label("Label", image.transform, font, value, 0, 0, width, height);
            label.alignment = TextAlignmentOptions.Center;
            Box("Underline", image.transform, 0, height - 2, width, 2, DemoVisuals.Cyan);
            return button;
        }

        public static Image Fill(string name, Transform parent, float x, float y, float width, float height)
        {
            var fill = Box(name, parent, x, y, width, height, DemoVisuals.Cyan);
            fill.sprite = PrefabAuthoring.Sprite("Square");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            return fill;
        }
    }
}
