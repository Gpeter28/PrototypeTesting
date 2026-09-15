namespace Peter28.System.EventSystem
{
    public readonly struct DamageAppliedEvent
    {
        public int Amount { get; }
        public int RemainingHealth { get; }

        public DamageAppliedEvent(int amount, int remainingHealth)
        {
            Amount = amount;
            RemainingHealth = remainingHealth;
        }
    }
}
