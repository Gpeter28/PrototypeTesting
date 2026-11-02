using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.TalentTreeSystem
{
    [Serializable]
    public sealed class TalentTreeData
    {
        public int Version = 1;
        public string Id = "adventurer";
        public string Name = "星火 · 冒险者天赋";
        [Tooltip("角色等级上限，默认 70。")]
        public int MaxPlayerLevel = 70;
        [Tooltip("从此角色等级开始，每一级都奖励天赋点；1 表示 1 级即有 1 点。")]
        public int FirstPointLevel = 1;
        [Tooltip("每一级奖励的天赋点，默认 1。")]
        public int PointsPerLevel = 1;
        [Tooltip("普通层的投入解锁步长，默认每 5 点解锁一层。")]
        public int PointsPerTier = 5;
        [Tooltip("所有普通天赋的最高等级；单个天赋可设置更低上限。")]
        public int NormalTalentMaxRank = 8;
        public List<TalentTierData> Tiers = new List<TalentTierData>();

        public int EarnedPoints(int playerLevel)
        {
            int levels = Math.Max(0, Math.Min(playerLevel, MaxPlayerLevel) - FirstPointLevel + 1);
            return levels * PointsPerLevel;
        }

        public int RequiredPoints(TalentTierData tier)
        {
            return tier.RequiredSpentPoints >= 0 ? tier.RequiredSpentPoints : tier.TierIndex * PointsPerTier;
        }

        public int RankLimit(TalentTierData tier, TalentData talent)
        {
            if (tier.IsMajorSkillRow)
            {
                return 1;
            }
            return talent.MaxRank > 0 ? talent.MaxRank : NormalTalentMaxRank;
        }
    }
}
