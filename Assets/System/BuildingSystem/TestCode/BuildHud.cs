using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Peter28.System.BuildingSystem
{
    public sealed class BuildHud : MonoBehaviour
    {
        public BuildingController Controller;
        public Font ChineseFont;
        public Canvas Canvas { get; private set; }
        private TMP_FontAsset font;
        private RectTransform root;
        private TextMeshProUGUI status;
        private TextMeshProUGUI metrics;
        private TextMeshProUGUI notice;
        private TextMeshProUGUI selection;
        private RectTransform statePanel;
        private GameObject menu;
        private BuildRadialGraphic radial;
        private readonly Color accent = new Color(0.26f, 0.95f, 0.8f);
        private readonly Color ink = new Color(0.035f, 0.065f, 0.09f, 0.94f);
        private readonly string[] names = { "地板", "墙体", "坡道", "立柱" };

        private void Start()
        {
            font = TMP_FontAsset.CreateFontAsset(ChineseFont);
            font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            font.isMultiAtlasTexturesEnabled = true;
            GameObject canvasObject = new GameObject("Construction HUD", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas = canvasObject.GetComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            UnityEngine.UI.CanvasScaler scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;
            root = canvasObject.GetComponent<RectTransform>();
            Label(root, "FIELDWORK  /  建造实验室", new Vector2(0f, 1f), new Vector2(32f, -26f), new Vector2(700f, 48f), 30f, Color.white);
            Label(root, "3D MAP BUILDER     /     PROTOTYPE 01", new Vector2(0f, 1f), new Vector2(34f, -76f), new Vector2(650f, 26f), 14f, accent);
            metrics = Label(root, "", Vector2.one, new Vector2(-32f, -28f), new Vector2(410f, 65f), 19f, Color.white);
            metrics.alignment = TextAlignmentOptions.TopRight;
            RectTransform guide = Panel(root, new Vector2(0f, 1f), new Vector2(32f, -132f), new Vector2(260f, 238f), ink);
            Label(guide, "建造流程", new Vector2(0f, 1f), new Vector2(20f, -17f), new Vector2(220f, 30f), 20f, accent);
            Label(guide, "01   Tab 圆形菜单选建筑\n02   移动鼠标，预览吸附网格\n03   R 旋转，Q / E 切换层高\n04   青色可放，红色不可放\n05   左键确认，右键拆除", new Vector2(0f, 1f),
                new Vector2(20f, -64f), new Vector2(225f, 163f), 16f, new Color(0.85f, 0.9f, 0.92f));
            selection = Label(root, "", new Vector2(0.5f, 0f), new Vector2(0f, 172f), new Vector2(700f, 40f), 25f, Color.white);
            selection.alignment = TextAlignmentOptions.Center;
            statePanel = Panel(root, new Vector2(0.5f, 0f), new Vector2(0f, 125f), new Vector2(680f, 44f), ink);
            status = Label(statePanel, "", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(650f, 40f), 19f, accent);
            status.alignment = TextAlignmentOptions.Center;
            notice = Label(root, "", new Vector2(0.5f, 0f), new Vector2(0f, 75f), new Vector2(1150f, 30f), 16f, Color.white);
            notice.alignment = TextAlignmentOptions.Center;
            RectTransform footer = Panel(root, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(1600f, 44f), ink);
            Label(footer, "WASD 平移   ·   中键拖动环视   ·   滚轮缩放   ·   Home 复位     |     1–4 选择   Z 撤销   Y 重做   F5 保存   F9 载入   Esc 暂停",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1540f, 34f), 15f, new Color(0.8f, 0.87f, 0.9f)).alignment = TextAlignmentOptions.Center;
            CreateMenu();
        }

        private void CreateMenu()
        {
            RectTransform shade = Panel(root, Vector2.one * 0.5f, Vector2.zero, new Vector2(5000f, 5000f), new Color(0.01f, 0.025f, 0.04f, 0.52f));
            menu = shade.gameObject;
            GameObject ring = new GameObject("Radial selection", typeof(RectTransform), typeof(BuildRadialGraphic));
            ring.transform.SetParent(shade, false);
            RectTransform rect = ring.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(440f, 440f);
            radial = ring.GetComponent<BuildRadialGraphic>();
            radial.raycastTarget = false;
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90f + 45f) * Mathf.Deg2Rad;
                Vector2 position = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * 148f;
                Label(rect, "0" + (i + 1) + "\n" + names[i], Vector2.one * 0.5f, position, new Vector2(110f, 85f), 24f, Color.white).alignment = TextAlignmentOptions.Center;
            }
            Label(rect, "选择建筑\n松开 Tab", Vector2.one * 0.5f, Vector2.zero, new Vector2(160f, 90f), 18f, Color.white).alignment = TextAlignmentOptions.Center;
            Label(rect, "移动鼠标选择方向 · 中心区域取消选择", Vector2.one * 0.5f, new Vector2(0f, -265f), new Vector2(650f, 40f), 19f, Color.white).alignment = TextAlignmentOptions.Center;
            menu.SetActive(false);
        }

        private void Update()
        {
            if (root == null)
            {
                return;
            }
            menu.SetActive(Controller.MenuOpen);
            selection.gameObject.SetActive(!Controller.MenuOpen);
            statePanel.gameObject.SetActive(!Controller.MenuOpen);
            notice.gameObject.SetActive(!Controller.MenuOpen);
            if (Controller.MenuOpen && Mouse.current != null)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(radial.rectTransform, Mouse.current.position.ReadValue(), null, out Vector2 local);
                int index = -1;
                if (local.magnitude >= 85f)
                {
                    float angle = (Mathf.Atan2(local.x, local.y) * Mathf.Rad2Deg + 360f) % 360f;
                    index = Mathf.FloorToInt(angle / 90f);
                    Controller.Select((BuildKind)index);
                }
                radial.SetHighlight(index);
            }
            selection.text = names[(int)Controller.Selected] + "  /  " + Controller.Rotation * 90 + "°  /  " + Controller.Level * 3 + " m";
            metrics.text = "已建造  " + Controller.Count.ToString("00") + "\n网格 3 m  ·  第 " + Controller.Level + " 层";
            status.text = Controller.Suspended ? "建造已暂停 · Esc 恢复" : Controller.Reason;
            status.color = Controller.CanPlace ? accent : new Color(1f, 0.43f, 0.39f);
            notice.text = Controller.Notice;
        }

        private RectTransform Panel(Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            UnityEngine.UI.Image image = panel.GetComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private TextMeshProUGUI Label(Transform parent, string text, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, Color color)
        {
            GameObject label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(parent, false);
            TextMeshProUGUI component = label.GetComponent<TextMeshProUGUI>();
            component.font = font;
            component.text = text;
            component.fontSize = fontSize;
            component.color = color;
            component.raycastTarget = false;
            component.textWrappingMode = TextWrappingModes.Normal;
            RectTransform rect = component.rectTransform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return component;
        }

        private void OnDestroy()
        {
            if (font != null)
            {
                foreach (Texture2D atlas in font.atlasTextures)
                {
                    Destroy(atlas);
                }
                Destroy(font.material);
                Destroy(font);
            }
        }
    }
}
