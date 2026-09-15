using global::System;

namespace Peter28.System.EventSystem
{
    /// <summary>Single-target demo only. Owns state; notifications never perform settlement.</summary>
    public sealed class DemoDamageSystem
    {
        private readonly IEventSystem events;

        public int Health { get; private set; } = 100;
        public int MaximumHealth { get; } = 100;

        public DemoDamageSystem(IEventSystem events)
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
            events.Publish(new DamageAppliedEvent(previous - current, current));
            events.Publish(new HealthChangedEvent(previous, current));
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || Health == MaximumHealth)
            {
                return;
            }

            int previous = Health;
            Health += Math.Min(amount, MaximumHealth - Health);
            events.Publish(new HealthChangedEvent(previous, Health));
        }
    }
}
