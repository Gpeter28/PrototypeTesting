namespace GameEvents.Demo
{
    public readonly struct HealthChangedEvent
    {
        public int PreviousHealth { get; }
        public int CurrentHealth { get; }

        public HealthChangedEvent(int previousHealth, int currentHealth)
        {
            PreviousHealth = previousHealth;
            CurrentHealth = currentHealth;
        }
    }
}
