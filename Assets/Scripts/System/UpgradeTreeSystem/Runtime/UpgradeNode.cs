using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.UpgradeTreeSystem
{
    [global::System.Serializable]
    public sealed class UpgradeNode
    {
        public string Id;
        public string Title = "新升级";
        [TextArea(2, 5)] public string Description = "填写此升级的用途。";
        public string Symbol = "+";
        public Sprite Icon;
        public Vector2 Position;
        [Min(0)] public int Cost = 45;
        [Min(1f)] public float CostGrowth = 1.6f;
        [Min(1)] public int MaxLevel = 1;
        public bool StartsUnlocked;
        public UpgradeRequirementMode PrerequisiteMode;
        public List<UpgradePrerequisite> Prerequisites = new List<UpgradePrerequisite>();
        public UpgradeRequirementMode ConditionMode;
        public List<UpgradeCondition> Conditions = new List<UpgradeCondition>();
        public List<UpgradeEffect> Effects = new List<UpgradeEffect>();

        public int Price(int level)
        {
            // Unity serializes the multiplier as a float; discard its binary noise before ceiling.
            double multiplier = global::System.Math.Round(CostGrowth, 6);
            double price = Cost * global::System.Math.Pow(multiplier, Mathf.Clamp(level, 0, 100));
            return (int)global::System.Math.Min(int.MaxValue, global::System.Math.Max(0d, global::System.Math.Ceiling(price)));
        }
    }
}
