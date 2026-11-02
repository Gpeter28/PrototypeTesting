using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public readonly struct SpawnRequest
    {
        public Vector2 Position { get; }
        public Vector2 Direction { get; }
        public ProjectileContext Context { get; }
        public int ExcludedTarget { get; }

        public SpawnRequest(Vector2 position, Vector2 direction, ProjectileContext context, int excludedTarget = -1)
        {
            Position = position;
            Direction = direction.sqrMagnitude > .000001f ? direction.normalized : Vector2.right;
            Context = context;
            ExcludedTarget = excludedTarget;
        }
    }
}
