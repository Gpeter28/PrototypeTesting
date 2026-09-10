using global::System;

namespace Peter28.System.EventSystem
{
    /// <summary>Single-target demo only. Owns state; notifications never perform settlement.</summary>
    public sealed class DemoDamageSystemDeparted
    {
        private readonly IEventSystemDeparted events;

        public int Health { get; private set; } = 100;
        public int MaximumHealth { get; } = 100;

        public DemoDamageSystemDeparted(IEventSystemDeparted events)
        {
            this.events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public void ApplyDamage(int amount)
        {
            if (amount <= 0 || Health == 0)
            {
                return;
            }

            int previous = Health;
            Health -= Math.Min(amount, Health);
            int current = Health;
            events.Send(EventIdDeparted.DamageApplied, previous - current, current);
            events.Send(EventIdDeparted.HealthChanged, previous, current);
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || Health == MaximumHealth)
            {
                return;
            }

            int previous = Health;
            Health += Math.Min(amount, MaximumHealth - Health);
            events.Send(EventIdDeparted.HealthChanged, previous, Health);
        }
    }
}
