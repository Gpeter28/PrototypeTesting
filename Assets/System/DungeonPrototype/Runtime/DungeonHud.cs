using global::System;
using TMPro;
using UnityEngine;
using UiEventSystem = UnityEngine.EventSystems.EventSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Peter28.System.DungeonPrototype
{
    internal sealed class DungeonHud : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(13, 23, 31, 244);
        private static readonly Color Slate = new Color32(24, 39, 48, 255);
        private static readonly Color Text = new Color32(233, 244, 242, 255);
        private static readonly Color Muted = new Color32(159, 181, 188, 255);
        private static readonly Color Gold = new Color32(235, 182, 97, 255);
        private static readonly Color Teal = new Color32(99, 227, 211, 255);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = Vector2.one;
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        private readonly TMP_Text[] cooldowns = new TMP_Text[4];
        private readonly Image[] meters = new Image[4];
        private readonly Image[] masks = new Image[4];
        private RectTransform root;
        private TMP_Text objective;
        private TMP_Text zone;
        private TMP_Text location;
        private TMP_Text healthText;
        private TMP_Text state;
        private TMP_Text resultTitle;
        private TMP_Text resultSummary;
        private Image healthBar;
        private Image damageFlash;
        private RectTransform reward;
        private RectTransform results;
        private float healthDisplayed = 1f;
        private float flashUntil;
        private int lastPhase = -1;

        public void Initialize(Camera camera, Action<int> selectReward, Action restart)
        {
            var canvas = new GameObject("Vault interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            root = (RectTransform)canvas.transform;
            Canvas screen = canvas.GetComponent<Canvas>();
            screen.renderMode = RenderMode.ScreenSpaceCamera;
            screen.worldCamera = camera;
            screen.planeDistance = 1f;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (UiEventSystem.current == null)
            {
                var events = new GameObject("Vault input", typeof(UiEventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }

            damageFlash = FillScreen("Damage flash", new Color(0.8f, 0.1f, 0.15f, 0f));
            RectTransform title = Plate(root, "Identity", TopLeft, new Vector2(164f, -66f), new Vector2(280f, 80f));
            Rule(title, Gold, new Vector2(-137f, 0f), new Vector2(3f, 80f));
            Label(title, "S U N K E N   V A U L T", 21, Text, new Vector2(18f, 15f), new Vector2(242f, 27f), TextAlignmentOptions.Left);
            location = Label(title, "", 13, Muted, new Vector2(18f, -16f), new Vector2(242f, 20f), TextAlignmentOptions.Left);

            RectTransform progress = Plate(root, "Objective", TopRight, new Vector2(-174f, -66f), new Vector2(300f, 80f));
            zone = Label(progress, "", 13, Gold, new Vector2(0f, 17f), new Vector2(272f, 22f), TextAlignmentOptions.Right);
            objective = Label(progress, "", 18, Text, new Vector2(0f, -12f), new Vector2(272f, 24f), TextAlignmentOptions.Right);

            RectTransform status = Plate(root, "Health and skills", Bottom, new Vector2(0f, 72f), new Vector2(712f, 100f));
            Rule(status, Gold, new Vector2(0f, 49f), new Vector2(712f, 2f));
            healthText = Label(status, "", 26, Text, new Vector2(20f, 15f), new Vector2(181f, 30f), TextAlignmentOptions.Left);
            state = Label(status, "VITALITY", 12, Teal, new Vector2(21f, -31f), new Vector2(180f, 19f), TextAlignmentOptions.Left);
            Image trough = Panel(status, "Health trough", Center, new Vector2(-245f, -11f), new Vector2(181f, 7f), Slate);
            healthBar = Meter(trough.rectTransform, "Health", new Vector2(181f, 7f), Teal);
            MakeSkill(status, 0, -67f, "LMB", "SLASH", "Melee", Gold);
            MakeSkill(status, 1, 47f, "Q", "FROST", "Slows enemies", Teal);
            MakeSkill(status, 2, 161f, "E", "WARD", "Blocks one hit", new Color32(140, 173, 255, 255));
            MakeSkill(status, 3, 275f, "SPACE", "DASH", "Evade", Text);

            Label(root, "WASD  Move     /     Mouse  Aim     /     R  Restart", 13, Muted,
                new Vector2(0f, 11f), new Vector2(520f, 18f), TextAlignmentOptions.Center, Bottom);
            reward = Modal("Reward");
            Label(reward, "CHAMBER CLEARED", 15, Gold, new Vector2(0f, 101f), new Vector2(400f, 25f));
            Label(reward, "Choose a boon", 36, Text, new Vector2(0f, 55f), new Vector2(470f, 49f));
            ActionButton(reward, "1  /  Tempered Blade", "+8 damage for this run", -136f, -34f, Gold, () => selectReward(1));
            ActionButton(reward, "2  /  Restorative Light", "Recover 40 vitality", 136f, -34f, Teal, () => selectReward(2));

            results = Modal("Run result");
            Label(results, "EXPEDITION COMPLETE", 15, Gold, new Vector2(0f, 100f), new Vector2(400f, 25f));
            resultTitle = Label(results, "", 36, Text, new Vector2(0f, 54f), new Vector2(470f, 48f));
            resultSummary = Label(results, "", 16, Muted, new Vector2(0f, 11f), new Vector2(460f, 25f));
            ActionButton(results, "R  /  New expedition", "", 0f, -62f, Teal, restart);
            reward.parent.gameObject.SetActive(false);
            results.parent.gameObject.SetActive(false);
        }

        public void FlashDamage()
        {
            flashUntil = Time.unscaledTime + 0.24f;
        }

        public void Refresh(float health, int seed, int depth, int cleared, int total, int alive, bool boss,
            bool choosing, bool won, bool ward, float slash, float frost, float shield, float dash)
        {
            int phase = won ? 3 : health <= 0f ? 4 : choosing ? 2 : alive > 0 ? 1 : 0;
            if (phase != lastPhase)
            {
                lastPhase = phase;
                reward.parent.gameObject.SetActive(phase == 2);
                results.parent.gameObject.SetActive(phase >= 3);
                CanvasGroup rewardGroup = reward.parent.GetComponent<CanvasGroup>();
                CanvasGroup resultGroup = results.parent.GetComponent<CanvasGroup>();
                rewardGroup.alpha = 0f;
                resultGroup.alpha = 0f;
            }
            if (phase >= 2)
            {
                CanvasGroup group = (phase == 2 ? reward : results).parent.GetComponent<CanvasGroup>();
                group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 6f);
            }
            location.text = $"SEED {seed}    /    DEPTH {depth:00}";
            zone.text = $"{cleared:00} / {total:00}    CHAMBERS CLEARED";
            objective.text = phase == 1 ? (boss ? "Defeat the Vault Guardian" : $"Defeat the remaining enemies   {alive:00}") : "Find the Vault Guardian";
            healthText.text = $"{Mathf.CeilToInt(health):00} <size=15>/ 100</size>";
            state.text = ward ? "WARD ACTIVE" : "VITALITY";
            healthDisplayed = Mathf.MoveTowards(healthDisplayed, health / 100f, Time.unscaledDeltaTime * 1.9f);
            healthBar.rectTransform.localScale = new Vector3(healthDisplayed, 1f, 1f);
            healthBar.color = ward ? new Color32(140, 173, 255, 255) : Teal;
            damageFlash.color = new Color(0.75f, 0.11f, 0.16f, Mathf.Clamp01((flashUntil - Time.unscaledTime) / 0.24f) * 0.23f);
            SetSkill(0, slash, 0.32f);
            SetSkill(1, frost, 3f);
            SetSkill(2, shield, 7f);
            SetSkill(3, dash, 1.05f);
            if (phase >= 3)
            {
                resultTitle.text = won ? "Guardian defeated" : "Lost to the depths";
                resultSummary.text = $"{cleared} of {total} chambers cleared   /   Seed {seed}";
            }
        }

        private void MakeSkill(RectTransform parent, int index, float x, string key, string label, string hint, Color accent)
        {
            RectTransform box = Panel(parent, label, Center, new Vector2(x, 0f), new Vector2(107f, 77f), Slate).rectTransform;
            Rule(box, accent, new Vector2(0f, 37f), new Vector2(107f, 2f));
            Label(box, key, 13, accent, new Vector2(8f, 22f), new Vector2(58f, 17f), TextAlignmentOptions.Left);
            cooldowns[index] = Label(box, "", 13, Muted, new Vector2(31f, 22f), new Vector2(34f, 17f), TextAlignmentOptions.Right);
            Label(box, label, 19, Text, new Vector2(0f, 2f), new Vector2(96f, 23f));
            Label(box, hint, 11, Muted, new Vector2(0f, -19f), new Vector2(96f, 17f));
            meters[index] = Meter(box, "Readiness", new Vector2(107f, 3f), accent);
            meters[index].rectTransform.anchoredPosition = new Vector2(-53.5f, -37f);
            masks[index] = Panel(box, "Cooldown tint", Center, Vector2.zero, new Vector2(107f, 77f), new Color(0f, 0f, 0f, 0f));
        }

        private void SetSkill(int index, float seconds, float duration)
        {
            cooldowns[index].text = seconds > 0.05f ? seconds.ToString("0.0") : "RDY";
            float fraction = 1f - Mathf.Clamp01(seconds / duration);
            meters[index].rectTransform.localScale = new Vector3(fraction, 1f, 1f);
            masks[index].color = new Color(0f, 0f, 0f, (1f - fraction) * 0.24f);
        }

        private RectTransform Modal(string name)
        {
            Image scrim = FillScreen(name + " scrim", new Color(0.025f, 0.048f, 0.064f, 0.78f));
            scrim.raycastTarget = true;
            scrim.gameObject.AddComponent<CanvasGroup>();
            RectTransform frame = Plate(scrim.rectTransform, name, Center, new Vector2(0f, 32f), new Vector2(583f, 253f));
            Rule(frame, Gold, new Vector2(0f, 125f), new Vector2(583f, 2f));
            return frame;
        }

        private void ActionButton(RectTransform parent, string heading, string copy, float x, float y, Color accent, Action callback)
        {
            Image background = Panel(parent, heading, Center, new Vector2(x, y), new Vector2(253f, 76f), Slate);
            background.raycastTarget = true;
            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            ColorBlock tint = button.colors;
            tint.highlightedColor = new Color(1.27f, 1.27f, 1.27f);
            tint.selectedColor = tint.highlightedColor;
            tint.pressedColor = new Color(0.78f, 0.87f, 0.84f);
            tint.colorMultiplier = 1.35f;
            button.colors = tint;
            button.onClick.AddListener(() => callback());
            Rule(background.rectTransform, accent, new Vector2(-124f, 0f), new Vector2(3f, 76f));
            Label(background.rectTransform, heading, 17, Text, new Vector2(0f, copy.Length == 0 ? 0f : 12f), new Vector2(237f, 25f));
            if (copy.Length > 0)
            {
                Label(background.rectTransform, copy, 14, Muted, new Vector2(0f, -13f), new Vector2(237f, 22f));
            }
        }

        private Image FillScreen(string name, Color tint)
        {
            Image image = Panel(root, name, Center, Vector2.zero, Vector2.zero, tint);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            return image;
        }

        private static RectTransform Plate(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            return Panel(parent, name, anchor, position, size, Ink).rectTransform;
        }

        private static void Rule(RectTransform parent, Color tint, Vector2 position, Vector2 size)
        {
            Panel(parent, "Rule", Center, position, size, tint);
        }

        private static Image Meter(RectTransform parent, string name, Vector2 size, Color tint)
        {
            Image image = Panel(parent, name, Center, new Vector2(-size.x / 2f, 0f), size, tint);
            image.rectTransform.pivot = new Vector2(0f, 0.5f);
            return image;
        }

        private static Image Panel(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color tint)
        {
            RectTransform rect = Place(parent, name, anchor, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(RectTransform parent, string text, int size, Color tint, Vector2 position,
            Vector2 bounds, TextAlignmentOptions align = TextAlignmentOptions.Center, Vector2? anchor = null)
        {
            if (align == TextAlignmentOptions.Left && !anchor.HasValue)
            {
                position.x += (bounds.x - parent.sizeDelta.x) / 2f;
            }
            RectTransform rect = Place(parent, text.Length == 0 ? "Live label" : text, anchor ?? Center, position, bounds);
            TMP_Text label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = tint;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        private static RectTransform Place(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var child = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
