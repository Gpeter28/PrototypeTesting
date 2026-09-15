using UnityEngine;

namespace Peter28.System.EventSystem
{
    public sealed class EventDemoHud : MonoBehaviour
    {
        private EventSystemDemo demo;

        public int DisplayedHealth { get; private set; }
        public bool DisplayedPanelOpen { get; private set; }
        public int Notifications { get; private set; }

        public void Initialize(EventSystemDemo owner)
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
            demo.Events.Subscribe<HealthChangedEvent>(OnHealthChanged, this);
            demo.Events.Subscribe<PanelStateChangedEvent>(OnPanelChanged, this);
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
            if (demo != null && demo.Events != null)
            {
                demo.Events.UnregisterAll(this);
            }
        }
    }
}
