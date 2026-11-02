using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    // 每次有效命中都触发；无共享的单颗子弹状态，穿透命中也可触发。
    public sealed class FollowUpOnHit : IProjectileEffect
    {
        readonly DemoGame game;
        readonly ProjectileSpawner spawner;
        public FollowUpOnHit(DemoGame game, ProjectileSpawner spawner)
        {
            this.game = game;
            this.spawner = spawner;
        }

        public void OnHit(HitContext hit, ProjectileState state, DamageResult result)
        {
            var parent = hit.Attack;
            if (parent.Generation != 0 || parent.FollowUpCount <= 0)
            {
                return;
            }

            // 从命中位置搜索，排除刚命中的目标；没有合适目标就不发射。
            var target = FollowUpTargetFinder.FindNearest(game.Enemies, hit.Position, Mathf.Min(parent.MaxDistance, parent.Speed * parent.Lifetime), parent.Team, hit.TargetId);
            if (!target)
            {
                return;
            }

            Vector2 direction = target.Position - hit.Position;
            if (direction.sqrMagnitude < .000001f)
            {
                direction = hit.Direction;
            }

            var child = new ProjectileContext(parent.Owner, parent.Team, parent.FollowUpDamage, parent.Speed,
                parent.Lifetime, parent.MaxDistance, 0, 0, parent.Generation + 1,
                new StraightTrajectory(), parent.Sprite, parent.FollowUpTint);
            for (int i = 0; i < parent.FollowUpCount; i++)
            {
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
