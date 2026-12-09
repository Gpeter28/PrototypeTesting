using UnityEngine;

namespace Peter28.System.EventSystem
{
    public sealed class EventDemoHudDeparted : MonoBehaviour
    {
        private EventSystemDemoDeparted demo;

        public int DisplayedHealth { get; private set; }
        public bool DisplayedPanelOpen { get; private set; }
        public int Notifications { get; private set; }

        public void Initialize(EventSystemDemoDeparted owner)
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
            demo.Events.Register<int, int>(EventIdDeparted.HealthChanged, OnHealthChanged, this);
            demo.Events.Register<bool>(EventIdDeparted.PanelStateChanged, OnPanelChanged, this);
            DisplayedHealth = demo.Damage.Health;
            DisplayedPanelOpen = demo.PanelOpen;
        }

        private void OnHealthChanged(int previousHealth, int currentHealth)
        {
            DisplayedHealth = demo.Damage.Health;
            Notifications++;
        }

        private void OnPanelChanged(bool isOpen)
        {
            DisplayedPanelOpen = demo.PanelOpen;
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
