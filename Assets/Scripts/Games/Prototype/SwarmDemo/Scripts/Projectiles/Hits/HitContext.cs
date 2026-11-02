using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public readonly struct HitContext
    {
        public EnemyAgent Target { get; }
        public int TargetId { get; }
        public Vector2 Position { get; }
        public Vector2 Direction { get; }
        public ProjectileContext Attack { get; }

        public HitContext(EnemyAgent target, Vector2 position, Vector2 direction, ProjectileContext attack)
        {
            Target = target;
            TargetId = target.SpawnId;
            Position = position;
            Direction = direction;
            Attack = attack;
        }
    }
}
