using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class StraightTrajectory : IProjectileTrajectory
    {
        public Vector2 NextPosition(ProjectileContext context, ProjectileState state, float deltaTime)
        {
            return state.Position + state.Direction * context.Speed * deltaTime;
        }
    }
}
