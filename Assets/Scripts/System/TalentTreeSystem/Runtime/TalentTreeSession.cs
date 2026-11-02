using global::System;
using global::System.Collections.Generic;
using Peter28.System.JsonStorageSystem;

namespace Peter28.System.TalentTreeSystem
{
    public sealed class TalentTreeSession
    {
        private readonly Dictionary<string, int> ranks = new Dictionary<string, int>();
        private readonly Dictionary<string, TalentData> talents = new Dictionary<string, TalentData>();
        private readonly Dictionary<string, TalentTierData> tiers = new Dictionary<string, TalentTierData>();
        private readonly List<TalentData> unlockOrder = new List<TalentData>();

        public TalentTreeData Configuration
        {
            get;
        }
        public event Action Changed;

        public int PlayerLevel
        {
            get; private set;
        }
        public int SpentPoints
        {
            get; private set;
        }

        public int AvailablePoints
        {
            get
            {
                return Configuration.EarnedPoints(PlayerLevel) - SpentPoints;
            }
        }

        public TalentTreeSession(TalentTreeData configuration, int playerLevel = 1)
        {
            if (!TalentTreeValidation.Validate(configuration, out string error))
            {
                throw new ArgumentException(error, nameof(configuration));
            }
            Configuration = JsonStorage.Deserialize<TalentTreeData>(JsonStorage.Serialize(configuration));
            foreach (TalentTierData tier in Configuration.Tiers)
            {
                foreach (TalentData talent in tier.Talents)
                {
                    talents.Add(talent.Id, talent);
                    tiers.Add(talent.Id, tier);
                    unlockOrder.Add(talent);
                }
            }
            unlockOrder.Sort((left, right) =>
            {
                int leftThreshold = Configuration.RequiredPoints(tiers[left.Id]);
                int rightThreshold = Configuration.RequiredPoints(tiers[right.Id]);
                return leftThreshold.CompareTo(rightThreshold);
            });
            PlayerLevel = Math.Clamp(playerLevel, 1, Configuration.MaxPlayerLevel);
        }

        public int Rank(string id)
        {
            return ranks.TryGetValue(id, out int rank) ? rank : 0;
        }

        public bool TierUnlocked(TalentTierData tier)
        {
            return PlayerLevel >= tier.RequiredPlayerLevel && SpentPoints >= Configuration.RequiredPoints(tier);
        }

        public bool CanLearn(string id, out string reason)
        {
            if (!talents.TryGetValue(id, out TalentData talent))
            {
                reason = "天赋不存在。";
                return false;
            }
            TalentTierData tier = tiers[id];
            if (Rank(id) >= Configuration.RankLimit(tier, talent))
            {
                reason = "已达到最高等级。";
                return false;
            }
            if (tier.Exclusive)
            {
                foreach (TalentData sibling in tier.Talents)
                {
                    if (sibling.Id != id && Rank(sibling.Id) > 0)
                    {
                        reason = "同一行只能选择一个技能。右键退回已选技能后可重新选择。";
                        return false;
                    }
                }
            }
            if (!TierUnlocked(tier))
            {
                reason = "需要角色 " + tier.RequiredPlayerLevel + " 级，累计投入 " + Configuration.RequiredPoints(tier) + " 点。";
                return false;
            }
            if (AvailablePoints < talent.PointCostPerRank)
            {
                reason = "剩余天赋点不足。";
                return false;
            }
            reason = "投入 " + talent.PointCostPerRank + " 点学习。";
            return true;
        }

        public bool Learn(string id, out string reason)
        {
            if (!CanLearn(id, out reason))
            {
                return false;
            }
            ranks[id] = Rank(id) + 1;
            SpentPoints += talents[id].PointCostPerRank;
            Changed?.Invoke();
            return true;
        }

        public bool Refund(string id, out string reason)
        {
            if (!talents.TryGetValue(id, out TalentData talent))
            {
                reason = "天赋不存在。";
                return false;
            }
            if (!ranks.TryGetValue(id, out int rank))
            {
                reason = "该天赋尚未学习，不能继续降级。";
                return false;
            }
            if (!RanksReachable(ranks, id))
            {
                reason = "降级会使已学天赋不满足解锁条件，请先退回高层天赋。";
                return false;
            }
            if (rank == 1)
            {
                ranks.Remove(id);
            }
            else
            {
                ranks[id] = rank - 1;
            }
            SpentPoints -= talent.PointCostPerRank;
            reason = "天赋降低 1 级，返还 " + talent.PointCostPerRank + " 点。";
            Changed?.Invoke();
            return true;
        }

        public bool SetPlayerLevel(int level, out string reason)
        {
            if (level < 1 || level > Configuration.MaxPlayerLevel)
            {
                reason = "角色等级范围：1～" + Configuration.MaxPlayerLevel;
                return false;
            }
            if (Configuration.EarnedPoints(level) < SpentPoints)
            {
                reason = "已投入点数超过目标等级可获得的点数，请先重置。";
                return false;
            }
            foreach (KeyValuePair<string, int> rank in ranks)
            {
                if (tiers[rank.Key].RequiredPlayerLevel > level)
                {
                    reason = "已有技能需要更高角色等级，请先重置。";
                    return false;
                }
            }
            PlayerLevel = level;
            reason = "角色等级已设为 " + level;
            Changed?.Invoke();
            return true;
        }

        public void ResetTalents()
        {
            ranks.Clear();
            SpentPoints = 0;
            Changed?.Invoke();
        }

        public float Effect(string statId)
        {
            float total = 0f;
            foreach (KeyValuePair<string, int> rank in ranks)
            {
                foreach (TalentEffectData effect in talents[rank.Key].Effects)
                {
                    if (effect.StatId == statId)
                    {
                        total += effect.AmountPerRank * rank.Value;
                    }
                }
            }
            return total;
        }

        public TalentTreeState CaptureState()
        {
            var snapshot = new TalentTreeState
            {
                TreeId = Configuration.Id,
                PlayerLevel = PlayerLevel
            };
            foreach (KeyValuePair<string, int> rank in ranks)
            {
                snapshot.Ranks.Add(new TalentRankData
                {
                    TalentId = rank.Key,
                    Rank = rank.Value
                });
            }
            return snapshot;
        }

        public bool RestoreState(TalentTreeState saved, out string reason)
        {
            if (saved == null || saved.Version != 1 || saved.TreeId != Configuration.Id || saved.PlayerLevel < 1 || saved.PlayerLevel > Configuration.MaxPlayerLevel || saved.Ranks == null)
            {
                reason = "存档的版本、天赋树或角色等级不匹配。";
                return false;
            }
            var candidateRanks = new Dictionary<string, int>();
            var chosenRows = new HashSet<string>();
            long spent = 0;
            foreach (TalentRankData rank in saved.Ranks)
            {
                if (rank == null || string.IsNullOrWhiteSpace(rank.TalentId) || !candidateRanks.TryAdd(rank.TalentId, rank.Rank) || !talents.TryGetValue(rank.TalentId, out TalentData talent))
                {
                    reason = "存档含缺失或重复的天赋。";
                    return false;
                }
                TalentTierData tier = tiers[rank.TalentId];
                if (rank.Rank < 1 || rank.Rank > Configuration.RankLimit(tier, talent) || tier.RequiredPlayerLevel > saved.PlayerLevel || (tier.Exclusive && !chosenRows.Add(tier.Id)))
                {
                    reason = "存档违反等级上限、角色等级或同行互斥规则。";
                    return false;
                }
                spent += (long)rank.Rank * talent.PointCostPerRank;
            }
            if (spent > Configuration.EarnedPoints(saved.PlayerLevel))
            {
                reason = "存档使用的天赋点超过可获得点数。";
                return false;
            }
            if (!RanksReachable(candidateRanks))
            {
                reason = "存档存在未满足投入门槛的天赋。";
                return false;
            }
            ranks.Clear();
            foreach (KeyValuePair<string, int> rank in candidateRanks)
            {
                ranks.Add(rank.Key, rank.Value);
            }
            PlayerLevel = saved.PlayerLevel;
            SpentPoints = (int)spent;
            reason = "天赋进度已恢复。";
            Changed?.Invoke();
            return true;
        }

        private bool RanksReachable(IReadOnlyDictionary<string, int> candidateRanks, string refundId = null)
        {
            int reachableSpent = 0;
            foreach (TalentData talent in unlockOrder)
            {
                if (!candidateRanks.TryGetValue(talent.Id, out int rank))
                {
                    continue;
                }
                if (talent.Id == refundId)
                {
                    rank--;
                }
                if (rank == 0)
                {
                    continue;
                }
                if (Configuration.RequiredPoints(tiers[talent.Id]) > reachableSpent)
                {
                    return false;
                }
                reachableSpent += rank * talent.PointCostPerRank;
            }
            return true;
        }
    }
}
