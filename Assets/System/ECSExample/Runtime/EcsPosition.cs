using Unity.Entities;
using Unity.Mathematics;

namespace Peter28.System.ECSExample
{
    // Component 只保存数据；这里使用 0 到 1 的二维位置。
    public struct EcsPosition : IComponentData
    {
        public float2 Value;
    }
}
