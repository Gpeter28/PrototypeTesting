using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.TalentTreeSystem
{
    [Serializable]
    public sealed class TalentData
    {
        public string Id;
        public string Name;
        public string Description;
        public string Symbol;
        [Tooltip("0 使用树的普通天赋上限；大技能恒为 1 级。")]
        public int MaxRank;
        [Tooltip("每次升级消耗的天赋点，普通天赋和大技能都至少 1。累计投入门槛统计实际消耗点数。")]
        public int PointCostPerRank = 1;
        public List<TalentEffectData> Effects = new List<TalentEffectData>();
    }
}
