namespace Peter28.Games.Prototype.SwarmDemo
{
    public readonly struct ProjectileContact
    {
        public EnemyAgent Target { get; }
        public float Fraction { get; }

        public ProjectileContact(EnemyAgent target, float fraction)
        {
            Target = target;
            Fraction = fraction;
        }
    }
}
