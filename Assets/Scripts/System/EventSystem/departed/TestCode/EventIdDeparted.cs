namespace Peter28.System.EventSystem
{
    /// <summary>Demo event names and signatures; add new IDs here without adding payload classes.</summary>
    public static class EventIdDeparted
    {
        // Action<int actualDamage, int remainingHealth>
        public const string DamageApplied = "combat.damage_applied";
        // Action<int previousHealth, int currentHealth>
        public const string HealthChanged = "combat.health_changed";
        // Action<bool isOpen>
        public const string PanelStateChanged = "ui.panel_state_changed";
    }
}
