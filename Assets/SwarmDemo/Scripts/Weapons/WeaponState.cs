using UnityEngine;

namespace SwarmDemo
{
    // 局内强化只修改这份状态，不修改共享配置资产。
    public sealed class WeaponState
    {
        readonly ProjectileDefinition projectile;
        public float Damage;
        public float Interval;
        public float Range;
        public int Multishot;
        public int Pierce;
        public int Split;
        public int Power;
        public int Haste;
        public int Mobility;
        public int FollowUpCount;
        public int FollowUpPower;
        // 追击伤害单独成长，不随主弹伤害升级变化。
        public float FollowUpDamage
        {
            get
            {
                return 7f * (1 + FollowUpPower * .5f);
            }
        }

        public int ShotCount
        {
            get
            {
                return 1 + Multishot * 2;
            }
        }

        public float Spread
        {
            get
            {
                return Multishot * 18;
            }
        }

        public WeaponState(WeaponDefinition definition)
        {
            Damage = definition.damage;
            Interval = definition.fireInterval;
            Range = definition.range;
            projectile = definition.projectile;
        }

        public ProjectileContext Snapshot(Transform owner = null, CombatTeam team = CombatTeam.Player)
        {
            return new ProjectileContext(owner, team, Damage, projectile.speed, projectile.lifetime, projectile.maxDistance, projectile.pierce + Pierce, Split == 0 ? 0 : Split + 1, 0, projectile.trajectory.CreateTrajectory(), projectile.sprite, projectile.tint, FollowUpCount, FollowUpDamage);
        }
    }
}
