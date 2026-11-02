using Unity.Entities;
using Unity.Mathematics;

namespace Peter28.System.ECSExample
{
    public struct EcsVelocity : IComponentData
    {
        public float2 Value;
    }
}
