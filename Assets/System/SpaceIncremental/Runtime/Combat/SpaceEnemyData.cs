using Unity.Entities;
using Unity.Mathematics;

namespace Peter28.System.SpaceIncremental
{
    public struct SpaceEnemyData : IComponentData
    {
        public float2 Position;
        public float2 PreviousPosition;
        public float Health;
        public float MaxHealth;
        public float Speed;
        public float Radius;
        public int Value;
        public int Kind;
        public uint Sequence;
    }
}
