using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    // 效果对象无单颗子弹状态，可以共享。每颗子弹的触发次数保存在 state 中。
    public sealed class SplitOnHit : IProjectileEffect
    {
        readonly ProjectileSpawner spawner;
        public SplitOnHit(ProjectileSpawner spawner)
        {
            this.spawner = spawner;
        }

        public void OnHit(HitContext hit, ProjectileState state, DamageResult result)
        {
            var parent = hit.Attack;
            if (state.SplitTriggered || parent.Generation != 0 || parent.SplitCount <= 0)
            {
                return;
            }

            state.SplitTriggered = true;
            var child = new ProjectileContext(parent.Owner, parent.Team, parent.Damage * parent.SplitDamageMultiplier,
                parent.Speed, parent.Lifetime, parent.MaxDistance, 0, 0, parent.Generation + 1,
                parent.Trajectory, parent.Sprite, parent.SplitTint);
            for (int i = 0; i < parent.SplitCount; i++)
            {
                Vector2 direction = ShotPattern.Rotate(hit.Direction, ShotPattern.Angle(i, parent.SplitCount, parent.SplitSpread));
                spawner.Spawn(new SpawnRequest(hit.Position, direction, child, hit.TargetId));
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
