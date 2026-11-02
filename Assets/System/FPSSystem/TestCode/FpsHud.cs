using TMPro;
using UnityEngine;

namespace Peter28.System.FPSSystem
{
    public sealed class FpsHud : MonoBehaviour
    {
        public FpsSession Session;
        public TMP_FontAsset Font;
        private TextMeshProUGUI healthText;
        private TextMeshProUGUI ammoText;
        private TextMeshProUGUI waveText;
        private TextMeshProUGUI speedText;
        private TextMeshProUGUI stateText;
        private TextMeshProUGUI crosshair;
        private TextMeshProUGUI hitMarker;
        private TextMeshProUGUI banner;
        private TextMeshProUGUI overlayTitle;
        private TextMeshProUGUI overlayBody;
        private TextMeshProUGUI overlayPrompt;
        private GameObject overlay;
        private UnityEngine.UI.Image healthFill;
        private UnityEngine.UI.Image damageOverlay;
        private float damageAlpha;
        private RectTransform root;
        private FpsHealth observedHealth;
        private readonly Color cyan = new Color(0.35f, 0.95f, 0.9f);
        private readonly Color amber = new Color(1f, 0.66f, 0.25f);

        private void Start()
        {
            GameObject canvasObject = new GameObject("FPS HUD", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            UnityEngine.UI.CanvasScaler scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root = canvasObject.GetComponent<RectTransform>();
            damageOverlay = Panel("Damage flash", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.8f, 0.06f, 0.03f, 0f));
            Label("Brand", root, "VECTOR / 01", 26f, cyan, new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(400f, 50f));
            Label("Subtitle", root, "MOBILITY COMBAT LAB", 15f, Color.white, new Vector2(0f, 1f), new Vector2(42f, -77f), new Vector2(400f, 35f));
            waveText = Label("Wave", root, "", 22f, Color.white, Vector2.one, new Vector2(-40f, -35f), new Vector2(500f, 60f));
            waveText.alignment = TextAlignmentOptions.TopRight;
            healthText = Label("Health", root, "100", 45f, Color.white, Vector2.zero, new Vector2(40f, 130f), new Vector2(320f, 65f));
            Panel("Health background", root, Vector2.zero, Vector2.zero, new Vector2(40f, 58f), new Vector2(280f, 5f), new Color(1f, 1f, 1f, 0.18f));
            healthFill = Panel("Health fill", root, Vector2.zero, Vector2.zero, new Vector2(40f, 58f), new Vector2(280f, 5f), cyan);
            ammoText = Label("Ammo", root, "", 46f, Color.white, new Vector2(1f, 0f), new Vector2(-40f, 130f), new Vector2(400f, 65f));
            ammoText.alignment = TextAlignmentOptions.TopRight;
            Label("Rifle", root, "VX-30  /  R RELOAD", 17f, amber, new Vector2(1f, 0f), new Vector2(-40f, 62f), new Vector2(400f, 30f)).alignment = TextAlignmentOptions.TopRight;
            speedText = Label("Speed", root, "", 24f, cyan, new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(360f, 40f));
            speedText.alignment = TextAlignmentOptions.Center;
            stateText = Label("State", root, "", 16f, Color.white, new Vector2(0.5f, 0f), new Vector2(0f, 57f), new Vector2(360f, 30f));
            stateText.alignment = TextAlignmentOptions.Center;
            crosshair = Label("Crosshair", root, "+", 28f, new Color(1f, 1f, 1f, 0.85f), Vector2.one * 0.5f, Vector2.zero, new Vector2(60f, 60f));
            crosshair.alignment = TextAlignmentOptions.Center;
            hitMarker = Label("Hit marker", root, "×", 38f, amber, Vector2.one * 0.5f, Vector2.zero, new Vector2(60f, 60f));
            hitMarker.alignment = TextAlignmentOptions.Center;
            banner = Label("Wave banner", root, "", 28f, amber, new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(800f, 65f));
            banner.alignment = TextAlignmentOptions.Center;
            UnityEngine.UI.Image veil = Panel("Menu veil", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.025f, 0.045f, 0.07f, 0.78f));
            overlay = veil.gameObject;
            RectTransform menu = Panel("Menu", veil.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(880f, 580f), new Color(0.04f, 0.08f, 0.11f, 0.92f)).rectTransform;
            Panel("Accent", menu, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 4f), cyan);
            Label("Menu eyebrow", menu, "PETER28   /   FPS PROTOTYPE", 18f, cyan, new Vector2(0f, 1f), new Vector2(55f, -35f), new Vector2(760f, 40f));
            overlayTitle = Label("Menu title", menu, "VECTOR", 82f, Color.white, new Vector2(0f, 1f), new Vector2(50f, -90f), new Vector2(780f, 110f));
            overlayBody = Label("Menu body", menu, "", 24f, new Color(0.79f, 0.87f, 0.91f), new Vector2(0f, 1f), new Vector2(55f, -220f), new Vector2(770f, 260f));
            overlayPrompt = Label("Menu prompt", menu, "ENTER / CLICK TO DEPLOY     ·     F5 RESTART", 21f, amber, Vector2.zero, new Vector2(55f, 58f), new Vector2(770f, 40f));
        }

        private void OnEnable()
        {
            observedHealth = Session.Player.GetComponent<FpsHealth>();
            observedHealth.Damaged += OnDamage;
        }

        private void Update()
        {
            if (root == null)
            {
                return;
            }
            FpsMotor motor = Session.Player;
            FpsWeapon weapon = Session.Weapon;
            healthText.text = Mathf.CeilToInt(Session.PlayerHealth.Health) + " <size=18> / HP</size>";
            healthFill.rectTransform.sizeDelta = new Vector2(280f * Session.PlayerHealth.Health / Session.PlayerHealth.MaxHealth, 5f);
            healthFill.color = Session.PlayerHealth.Health < 35f ? amber : cyan;
            ammoText.text = weapon.Reloading ? "<size=26>RELOADING</size>" : weapon.Ammo.ToString("00") + " <size=23>/ " + weapon.MagazineSize + "</size>";
            waveText.text = "WAVE " + Session.Wave.ToString("00") + " / 03\n<size=16>" + Session.EnemiesRemaining + " HOSTILES   ·   " + Session.Kills + " ELIMINATED</size>";
            Vector3 velocity = motor.Velocity;
            speedText.text = new Vector2(velocity.x, velocity.z).magnitude.ToString("0.0") + " <size=14>M/S</size>";
            stateText.text = motor.Sliding ? "SLIDING / JUMP TO CARRY MOMENTUM" : (!motor.Grounded ? "AIR CONTROL" : (motor.Crouching ? "CROUCHED" : (motor.Sprinting ? "SPRINT" : "WASD MOVE   ·   SHIFT SPRINT   ·   CTRL SLIDE")));
            bool gameplay = Session.Started && !Session.Finished && !Session.Paused;
            crosshair.gameObject.SetActive(gameplay && Time.time >= weapon.HitMarkerUntil);
            hitMarker.gameObject.SetActive(gameplay && Time.time < weapon.HitMarkerUntil);
            banner.text = gameplay && Session.EnemiesRemaining == 0 ? "SECTOR CLEAR / NEXT WAVE INBOUND" : "";
            overlay.SetActive(!gameplay);
            overlayPrompt.text = Session.Paused ? "ENTER / ESC TO RESUME     ·     F5 RESTART" : "ENTER / CLICK TO DEPLOY     ·     F5 RESTART";
            if (!Session.Started)
            {
                overlayTitle.fontSize = 82f;
                overlayTitle.text = "VECTOR";
                overlayBody.text = "Clear three waves. Keep moving.\n\nWASD move  ·  SHIFT sprint  ·  SPACE jump\nCTRL / C crouch or slide  ·  Air-strafe to redirect\nLMB fire  ·  RMB aim  ·  R reload  ·  ESC pause";
            }
            else if (Session.Paused)
            {
                overlayTitle.fontSize = 82f;
                overlayTitle.text = "PAUSED";
                overlayBody.text = "ENTER / ESC to resume.\n\nSprint into a slide, then jump to keep momentum.\nJump / slide inputs are buffered before landing.\nHealth regenerates after four seconds out of fire.";
            }
            else
            {
                overlayTitle.text = Session.Victory ? "SECTOR CLEAR" : "SIGNAL LOST";
                overlayTitle.fontSize = Session.Victory ? 65f : 75f;
                overlayBody.text = Session.Kills + " eliminations  /  " + Session.Elapsed.ToString("0.0") + " seconds\n\n" + (Session.Victory ? "All three waves neutralized." : "Find cover. Regenerate. Re-enter the fight.") + "\n\nENTER / CLICK to run it again.";
            }
            damageAlpha = Mathf.MoveTowards(damageAlpha, 0f, Time.unscaledDeltaTime * 0.8f);
            damageOverlay.color = new Color(0.8f, 0.06f, 0.03f, damageAlpha);
        }

        private void OnDamage(float amount)
        {
            damageAlpha = 0.22f;
        }

        private UnityEngine.UI.Image Panel(string panelName, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Color color)
        {
            GameObject obj = new GameObject(panelName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMin == anchorMax ? anchorMin : new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            UnityEngine.UI.Image image = obj.GetComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private TextMeshProUGUI Label(string labelName, RectTransform parent, string text, float fontSize, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            GameObject obj = new GameObject(labelName, typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            TextMeshProUGUI label = obj.GetComponent<TextMeshProUGUI>();
            label.font = Font;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        private void OnDisable()
        {
            if (observedHealth != null)
            {
                observedHealth.Damaged -= OnDamage;
            }
        }
    }
}
