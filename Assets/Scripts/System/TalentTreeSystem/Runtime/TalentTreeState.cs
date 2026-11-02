using global::System;
using global::System.Collections.Generic;

namespace Peter28.System.TalentTreeSystem
{
    [Serializable]
    public sealed class TalentTreeState
    {
        public int Version = 1;
        public string TreeId;
        public int PlayerLevel = 1;
        public List<TalentRankData> Ranks = new List<TalentRankData>();
    }
}
