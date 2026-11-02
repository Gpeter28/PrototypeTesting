namespace Peter28.Games.Prototype.SwarmDemo
{
    public readonly struct DamageResult
    {
        public float AppliedDamage { get; }
        public bool Killed { get; }

        public DamageResult(float appliedDamage, bool killed)
        {
            AppliedDamage = appliedDamage;
            Killed = killed;
        }
    }
}
