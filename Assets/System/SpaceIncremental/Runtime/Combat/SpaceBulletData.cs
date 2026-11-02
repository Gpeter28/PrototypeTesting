using Unity.Entities;
using Unity.Mathematics;

namespace Peter28.System.SpaceIncremental
{
    public struct SpaceBulletData : IComponentData
    {
        public float2 Position;
        public float2 Direction;
        public float Speed;
        public float Damage;
        public float Radius;
        public float RemainingLifetime;
    }
}
