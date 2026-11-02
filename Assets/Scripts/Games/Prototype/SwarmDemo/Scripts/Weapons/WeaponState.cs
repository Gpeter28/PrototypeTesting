using UnityEngine;
using System.Collections.Generic;

namespace Peter28.Games.Prototype.SwarmDemo
{
    // 局内强化只修改这份状态，不修改共享配置资产。
    public sealed class WeaponState
    {
        readonly ProjectileDefinition projectile;
        readonly Dictionary<UpgradeKind, UpgradeDefinition> definitions = new Dictionary<UpgradeKind, UpgradeDefinition>();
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
                var definition = Definition(UpgradeKind.FollowUpPower);
                return definition.baseValue + FollowUpPower * definition.valuePerRank;
            }
        }

        public int ShotCount
        {
            get
            {
                return 1 + Mathf.RoundToInt(Multishot * Definition(UpgradeKind.Multishot).valuePerRank);
            }
        }

        public float Spread
        {
            get
            {
                return Multishot * Definition(UpgradeKind.Multishot).spreadPerRank;
            }
        }

        public int PierceCount
        {
            get
            {
                return Mathf.RoundToInt(Pierce * Definition(UpgradeKind.Pierce).valuePerRank);
            }
        }

        public int SplitCount
        {
            get
            {
                var definition = Definition(UpgradeKind.Split);
                return Split == 0 ? 0 : Mathf.RoundToInt(definition.baseValue + Split * definition.valuePerRank);
            }
        }

        public int FollowUpShots
        {
            get
            {
                return Mathf.RoundToInt(FollowUpCount * Definition(UpgradeKind.FollowUpCount).valuePerRank);
            }
        }

        public float MovementBonus
        {
            get
            {
                return Mobility * Definition(UpgradeKind.Mobility).valuePerRank;
            }
        }

        public UpgradeDefinition Definition(UpgradeKind kind)
        {
            return definitions[kind];
        }

        public WeaponState(WeaponDefinition definition, UpgradeDefinition[] upgrades)
        {
            Damage = definition.damage;
            Interval = definition.fireInterval;
            Range = definition.range;
            projectile = definition.projectile;
            foreach (var upgrade in upgrades)
            {
                definitions.Add(upgrade.kind, upgrade);
            }
        }

        public ProjectileContext Snapshot(Transform owner = null, CombatTeam team = CombatTeam.Player)
        {
            var split = Definition(UpgradeKind.Split);
            return new ProjectileContext(owner, team, Damage, projectile.speed, projectile.lifetime, projectile.maxDistance,
                projectile.pierce + PierceCount, SplitCount, 0, projectile.trajectory.CreateTrajectory(),
                null, null, FollowUpShots, FollowUpDamage, split.splitDamageMultiplier, split.splitSpread,
                split.projectileTint, Definition(UpgradeKind.FollowUpCount).projectileTint);
        }
    }
}
