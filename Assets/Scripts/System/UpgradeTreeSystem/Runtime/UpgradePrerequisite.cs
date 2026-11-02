using UnityEngine;

namespace Peter28.System.UpgradeTreeSystem
{
    [global::System.Serializable]
    public sealed class UpgradePrerequisite
    {
        [InspectorName("前置节点 ID")] public string NodeId;
        [Min(1), InspectorName("所需等级")] public int Level = 1;
    }
}
