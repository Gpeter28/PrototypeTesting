using UnityEngine;

namespace Peter28.System.UpgradeTreeSystem
{
    [global::System.Serializable]
    public sealed class UpgradeCondition
    {
        [InspectorName("条件类型")] public UpgradeConditionKind Kind;
        [InspectorName("显示说明")] public string Label;
        [InspectorName("标记 / 计数器键")] public string Key;
        [Min(1), InspectorName("章节 / 数量")] public int Amount = 1;
    }
}
