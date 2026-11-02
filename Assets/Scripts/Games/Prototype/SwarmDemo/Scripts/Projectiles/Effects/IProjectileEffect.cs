namespace Peter28.Games.Prototype.SwarmDemo
{
    public interface IProjectileEffect
    {
        void OnHit(HitContext hit, ProjectileState state, DamageResult result);
        void OnKill(HitContext hit, ProjectileState state, DamageResult result);
        void OnExpire(ProjectileContext context, ProjectileState state, ProjectileReleaseReason reason);
    }
}
