namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class ExplosionOnHit : IProjectileEffect
    {
        private readonly DemoGame game;

        public ExplosionOnHit(DemoGame owner)
        {
            game = owner;
        }

        public void OnHit(HitContext hit, ProjectileState state, DamageResult result)
        {
            if (hit.Attack.BlastRadius <= 0)
            {
                return;
            }
            AreaDamage.Apply(game, hit.Position, hit.Attack.BlastRadius, hit.Attack.Damage, hit.Target);
            if (game.Feedback)
            {
                game.Feedback.Slam(hit.Position, hit.Attack.BlastRadius);
            }
            else
            {
                game.Pulse(hit.Position, hit.Attack.Tint, hit.Attack.BlastRadius * 2);
            }
        }

        public void OnKill(HitContext hit, ProjectileState state, DamageResult result)
        {
        }

        public void OnExpire(ProjectileContext context, ProjectileState state, ProjectileReleaseReason reason)
        {
        }
    }
}
