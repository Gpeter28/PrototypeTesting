namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class HitResolver
    {
        readonly IProjectileEffect[] effects;
        public HitResolver(IProjectileEffect[] effects)
        {
            this.effects = effects;
        }

        // 返回是否耗尽穿透。生命周期结束仍由 Projectile 统一执行。
        public bool Resolve(HitContext hit, ProjectileState state)
        {
            return Resolve(hit, state, out _);
        }

        public bool Resolve(HitContext hit, ProjectileState state, out DamageResult result)
        {
            if (!hit.Target || !hit.Target.Alive || hit.Target.Team == hit.Attack.Team || !state.HitTargets.Add(hit.TargetId))
            {
                result = new DamageResult(0f, false);
                return false;
            }

            result = hit.Target.Hit(hit.Attack.Damage, hit.Direction);
            foreach (var effect in effects)
            {
                effect.OnHit(hit, state, result);
            }

            if (result.Killed)
            {
                foreach (var effect in effects)
                {
                    effect.OnKill(hit, state, result);
                }
            }

            if (state.RemainingPierce <= 0)
            {
                return true;
            }

            state.RemainingPierce--;
            return false;
        }

        public void Expire(ProjectileContext context, ProjectileState state, ProjectileReleaseReason reason)
        {
            if (reason != ProjectileReleaseReason.LifetimeExpired && reason != ProjectileReleaseReason.DistanceReached)
            {
                return;
            }

            foreach (var effect in effects)
            {
                effect.OnExpire(context, state, reason);
            }
        }
    }
}
