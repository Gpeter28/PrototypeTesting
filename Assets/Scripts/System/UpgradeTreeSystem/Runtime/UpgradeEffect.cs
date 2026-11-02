using UnityEngine;

namespace Peter28.System.UpgradeTreeSystem
{
    [global::System.Serializable]
    public sealed class UpgradeEffect
    {
        [InspectorName("属性键")] public string Stat = "efficiency";
        [InspectorName("每级增加值")] public float Amount = 1f;
    }
}
