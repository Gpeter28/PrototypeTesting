using UnityEngine;

namespace GameEvents.Demo
{
    public sealed class EventDemoHud : MonoBehaviour
    {
        private EventBusDemo demo;
        private EventSubscription healthSubscription;
        private EventSubscription panelSubscription;

        public int DisplayedHealth { get; private set; }
        public bool DisplayedPanelOpen { get; private set; }
        public int Notifications { get; private set; }

        public void Initialize(EventBusDemo owner)
        {
            ReleaseSubscriptions();
            demo = owner;
            if (isActiveAndEnabled)
            {
                Subscribe();
            }
        }

        private void OnEnable()
        {
            if (demo != null)
            {
                Subscribe();
            }
        }

        private void OnDisable()
        {
            ReleaseSubscriptions();
        }

        private void Subscribe()
        {
            ReleaseSubscriptions();
            healthSubscription = demo.Events.Subscribe<HealthChangedEvent>(OnHealthChanged);
            panelSubscription = demo.Events.Subscribe<PanelStateChangedEvent>(OnPanelChanged);
            DisplayedHealth = demo.Damage.Health;
            DisplayedPanelOpen = demo.PanelOpen;
        }

        private void OnHealthChanged(HealthChangedEvent message)
        {
            DisplayedHealth = message.CurrentHealth;
            Notifications++;
        }

        private void OnPanelChanged(PanelStateChangedEvent message)
        {
            DisplayedPanelOpen = message.IsOpen;
            Notifications++;
        }

        private void ReleaseSubscriptions()
        {
            healthSubscription?.Dispose();
            panelSubscription?.Dispose();
            healthSubscription = null;
            panelSubscription = null;
        }
    }
}
