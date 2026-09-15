using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.EventSystem
{
    public sealed class EventSystemDemoDeparted : MonoBehaviour
    {
        private EventSystemDeparted eventSystem;
        private readonly Queue<string> journal = new Queue<string>();
        private readonly List<EventSubscription> subscriptions = new List<EventSubscription>();
        private Vector2 scroll;

        public IEventSystemDeparted Events { get; private set; }
        public DemoDamageSystemDeparted Damage { get; private set; }
        public EventDemoHudDeparted Hud { get; private set; }
        public bool PanelOpen { get; private set; }
        public int DamageNotifications { get; private set; }

        private void Awake()
        {
            eventSystem = new EventSystemDeparted();
            Events = eventSystem;
            Damage = new DemoDamageSystemDeparted(Events);
            Hud = GetComponent<EventDemoHudDeparted>();
            Hud.Initialize(this);
        }

        private void OnEnable()
        {
            subscriptions.Add(Events.Register<int, int>(EventIdDeparted.DamageApplied, (amount, remainingHealth) =>
            {
                DamageNotifications++;
                Record("DamageApplied: " + amount + " actual damage");
            }));
            subscriptions.Add(Events.Register<int, int>(EventIdDeparted.HealthChanged, (previousHealth, currentHealth) =>
            {
                Record("HealthChanged: " + previousHealth + " -> " + currentHealth);
            }));
            subscriptions.Add(Events.Register<bool>(EventIdDeparted.PanelStateChanged, isOpen =>
            {
                Record("PanelStateChanged: " + (isOpen ? "opened" : "closed"));
            }));
        }

        private void OnDisable()
        {
            foreach (EventSubscription subscription in subscriptions)
            {
                subscription.Dispose();
            }

            subscriptions.Clear();
        }

        private void OnDestroy()
        {
            eventSystem?.Dispose();
        }

        public void TogglePanel()
        {
            PanelOpen = !PanelOpen;
            Events.Send(EventIdDeparted.PanelStateChanged, PanelOpen);
        }

        public void ToggleHud()
        {
            Hud.enabled = !Hud.enabled;
            Record(Hud.enabled ? "HUD subscribed + state resynced" : "HUD subscriptions disposed");
        }

        private void Record(string message)
        {
            journal.Enqueue(message);
            while (journal.Count > 10)
            {
                journal.Dequeue();
            }
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(0.4f, Mathf.Min(Screen.width / 900f, Screen.height / 650f));
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUILayout.BeginArea(new Rect(24, 24, 852, 600), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("EVENT SYSTEM / ID + DIRECT ARGUMENTS", new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold
            });
            GUILayout.Label("Register<int, int>(eventId, handler)  /  Send(eventId, previous, current)");
            GUILayout.Space(16);
            GUILayout.Label("Target health (business state): " + Damage.Health + " / 100");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Deal 15 damage", GUILayout.Height(40)))
            {
                Damage.ApplyDamage(15);
            }

            if (GUILayout.Button("Heal 10", GUILayout.Height(40)))
            {
                Damage.Heal(10);
            }

            if (GUILayout.Button("Restore health", GUILayout.Height(40)))
            {
                Damage.Heal(100);
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(12);
            GUILayout.Label("HUD health (event listener): " + Hud.DisplayedHealth + " / 100");
            Rect bar = GUILayoutUtility.GetRect(100, 22, GUILayout.ExpandWidth(true));
            GUI.Box(bar, GUIContent.none);
            Color previousColor = GUI.color;
            GUI.color = new Color(0.25f, 0.85f, 0.65f);
            GUI.DrawTexture(new Rect(bar.x + 2, bar.y + 2, (bar.width - 4) * Hud.DisplayedHealth / 100f, bar.height - 4), Texture2D.whiteTexture);
            GUI.color = previousColor;
            GUILayout.Label("HUD notifications: " + Hud.Notifications + "    Damage notifications: " + DamageNotifications);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Hud.enabled ? "Pause HUD listening" : "Resume HUD listening", GUILayout.Height(36)))
            {
                ToggleHud();
            }

            if (GUILayout.Button(PanelOpen ? "Close panel" : "Open panel", GUILayout.Height(36)))
            {
                TogglePanel();
            }

            GUILayout.EndHorizontal();
            GUILayout.Label("Panel state: " + PanelOpen + "    HUD panel: " + Hud.DisplayedPanelOpen);
            if (Hud.DisplayedPanelOpen)
            {
                GUILayout.Box("Inventory panel / updated through PanelStateChanged");
            }

            GUILayout.Label("Pause the HUD, deal damage, then resume: it reads current state without replaying old events.");
            GUILayout.Space(12);
            GUILayout.Label("EVENT JOURNAL (independent listener)");
            foreach (string message in journal)
            {
                GUILayout.Label(message);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUI.matrix = previousMatrix;
        }
    }
}
