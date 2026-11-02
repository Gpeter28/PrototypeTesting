using global::System;
using global::System.Collections.Generic;

namespace Peter28.System.TalentTreeSystem
{
    public static class TalentTreeValidation
    {
        public static bool Validate(TalentTreeData data, out string error)
        {
            if (data == null || data.Version != 1 || string.IsNullOrWhiteSpace(data.Id))
            {
                error = "天赋树配置为空、ID 为空或版本不支持。";
                return false;
            }
            if (data.MaxPlayerLevel < 1 || data.PointsPerLevel < 1 || data.PointsPerTier < 1 || data.NormalTalentMaxRank < 1 || data.FirstPointLevel < 1 || data.FirstPointLevel > data.MaxPlayerLevel)
            {
                error = "等级、点数和普通天赋上限必须为正数。";
                return false;
            }
            if ((long)data.MaxPlayerLevel * data.PointsPerLevel > int.MaxValue)
            {
                error = "可获得天赋点超过整数上限。";
                return false;
            }
            if (data.Tiers == null || data.Tiers.Count == 0)
            {
                error = "至少需要一个天赋层级。";
                return false;
            }
            var tierIds = new HashSet<string>(StringComparer.Ordinal);
            var talentIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (TalentTierData tier in data.Tiers)
            {
                if (tier == null || string.IsNullOrWhiteSpace(tier.Id) || !tierIds.Add(tier.Id))
                {
                    error = "层级 ID 为空或重复。";
                    return false;
                }
                if (tier.TierIndex < 0 || tier.RequiredSpentPoints < -1 || (long)tier.TierIndex * data.PointsPerTier > int.MaxValue || tier.RequiredPlayerLevel < 1 || tier.RequiredPlayerLevel > data.MaxPlayerLevel)
                {
                    error = "层级解锁条件无效：" + tier.Id;
                    return false;
                }
                if (tier.IsMajorSkillRow && !tier.Exclusive)
                {
                    error = "大技能行必须设为互斥选择：" + tier.Id;
                    return false;
                }
                if (tier.Talents == null || tier.Talents.Count == 0)
                {
                    error = "层级没有天赋：" + tier.Id;
                    return false;
                }
                foreach (TalentData talent in tier.Talents)
                {
                    if (talent == null || string.IsNullOrWhiteSpace(talent.Id) || !talentIds.Add(talent.Id))
                    {
                        error = "天赋 ID 为空或重复。";
                        return false;
                    }
                    if (talent.MaxRank < 0 || (!tier.IsMajorSkillRow && talent.MaxRank > data.NormalTalentMaxRank) || (tier.IsMajorSkillRow && talent.MaxRank > 1) || talent.PointCostPerRank < 1 || (long)data.RankLimit(tier, talent) * talent.PointCostPerRank > int.MaxValue)
                    {
                        error = "天赋等级或点数消耗无效：" + talent.Id;
                        return false;
                    }
                    if (talent.Effects == null)
                    {
                        error = "天赋效果列表为空：" + talent.Id;
                        return false;
                    }
                    foreach (TalentEffectData effect in talent.Effects)
                    {
                        if (effect == null || string.IsNullOrWhiteSpace(effect.StatId) || float.IsNaN(effect.AmountPerRank) || float.IsInfinity(effect.AmountPerRank))
                        {
                            error = "天赋效果无效：" + talent.Id;
                            return false;
                        }
                    }
                }
            }
            error = string.Empty;
            return true;
        }
    }
}
