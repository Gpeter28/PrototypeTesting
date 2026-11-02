using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.UpgradeTreeSystem
{
    [global::System.Serializable]
    public sealed class UpgradeTreeState
    {
        public List<UpgradeNodeRank> Ranks = new List<UpgradeNodeRank>();
        public int StoryChapter = 1;
        public List<string> StoryFlags = new List<string>();
        public List<UpgradeCounter> Counters = new List<UpgradeCounter>();

        public void Normalize()
        {
            Ranks = Ranks ?? new List<UpgradeNodeRank>();
            StoryFlags = StoryFlags ?? new List<string>();
            Counters = Counters ?? new List<UpgradeCounter>();
            StoryChapter = Mathf.Max(1, StoryChapter);
            HashSet<string> seen = new HashSet<string>();
            for (int i = Ranks.Count - 1; i >= 0; i--)
            {
                UpgradeNodeRank rank = Ranks[i];
                if (rank == null || string.IsNullOrEmpty(rank.Id) || !seen.Add(rank.Id))
                {
                    Ranks.RemoveAt(i);
                    continue;
                }
                rank.Level = Mathf.Max(0, rank.Level);
            }
        }

        public int Level(string id)
        {
            for (int i = 0; i < Ranks.Count; i++)
            {
                if (Ranks[i].Id == id)
                {
                    return Ranks[i].Level;
                }
            }
            return 0;
        }

        public void SetLevel(string id, int level)
        {
            for (int i = 0; i < Ranks.Count; i++)
            {
                if (Ranks[i].Id == id)
                {
                    Ranks[i].Level = Mathf.Max(0, level);
                    return;
                }
            }
            Ranks.Add(new UpgradeNodeRank
            {
                Id = id,
                Level = Mathf.Max(0, level)
            });
        }

        public int Counter(string key)
        {
            for (int i = 0; i < Counters.Count; i++)
            {
                if (Counters[i] != null && Counters[i].Key == key)
                {
                    return Counters[i].Value;
                }
            }
            return 0;
        }

        public void SetCounter(string key, int value)
        {
            for (int i = 0; i < Counters.Count; i++)
            {
                if (Counters[i] != null && Counters[i].Key == key)
                {
                    Counters[i].Value = Mathf.Max(0, value);
                    return;
                }
            }
            Counters.Add(new UpgradeCounter
            {
                Key = key,
                Value = Mathf.Max(0, value)
            });
        }
    }
}
