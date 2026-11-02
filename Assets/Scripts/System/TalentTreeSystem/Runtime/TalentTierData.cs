using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.TalentTreeSystem
{
    [Serializable]
    public sealed class TalentTierData
    {
        public string Id;
        public string Name;
        [Tooltip("从 0 开始。自动门槛 = TierIndex × PointsPerTier，与列表位置无关。")]
        public int TierIndex;
        [Tooltip("-1 使用自动门槛；0 或正数则明确指定累计投入点数。大技能默认 0。")]
        public int RequiredSpentPoints = -1;
        [Tooltip("角色等级条件，与投入点数条件同时满足后解锁。大技能示例为 10、30、60。")]
        public int RequiredPlayerLevel = 1;
        [Tooltip("大技能行：各技能最多 1 级，并要求 Exclusive 为 true。")]
        public bool IsMajorSkillRow;
        [Tooltip("同一行只允许选择一个天赋；重置后可重新选择。")]
        public bool Exclusive;
        public List<TalentData> Talents = new List<TalentData>();
    }
}
