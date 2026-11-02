using global::System.Collections.Generic;
using global::System.IO;
using Peter28.System.JsonStorageSystem;
using Peter28.System.UpgradeTreeSystem;

namespace Peter28.System.SpaceIncremental
{
    [global::System.Serializable]
    public sealed class SpaceProgress
    {
        public const int CurrentSchemaVersion = 1;
        public int SchemaVersion = CurrentSchemaVersion;
        public int Bank;
        public int CompletedRuns;
        public int TotalKills;
        public UpgradeTreeState TreeState = new UpgradeTreeState();

        public SpaceProgress Clone()
        {
            return JsonStorage.Deserialize<SpaceProgress>(JsonStorage.Serialize(this, false));
        }

        public void Validate()
        {
            if (SchemaVersion != CurrentSchemaVersion)
            {
                throw new InvalidDataException("不支持的星际增量存档版本：" + SchemaVersion + "。");
            }
            if (Bank < 0 || CompletedRuns < 0 || TotalKills < 0 || TreeState == null
                || TreeState.Ranks == null || TreeState.Counters == null || TreeState.StoryFlags == null
                || TreeState.StoryChapter < 1)
            {
                throw new InvalidDataException("星际增量存档的资源或成长状态无效。");
            }
            HashSet<string> rankIds = new HashSet<string>();
            foreach (UpgradeNodeRank rank in TreeState.Ranks)
            {
                if (rank == null || string.IsNullOrWhiteSpace(rank.Id) || rank.Level < 0 || !rankIds.Add(rank.Id))
                {
                    throw new InvalidDataException("星际增量存档含无效或重复升级 ID。");
                }
            }
            HashSet<string> counterIds = new HashSet<string>();
            foreach (UpgradeCounter counter in TreeState.Counters)
            {
                if (counter == null || string.IsNullOrWhiteSpace(counter.Key) || counter.Value < 0 || !counterIds.Add(counter.Key))
                {
                    throw new InvalidDataException("星际增量存档含无效或重复计数器。");
                }
            }
            foreach (string flag in TreeState.StoryFlags)
            {
                if (string.IsNullOrWhiteSpace(flag))
                {
                    throw new InvalidDataException("星际增量存档含空剧情标记。");
                }
            }
        }
    }
}
