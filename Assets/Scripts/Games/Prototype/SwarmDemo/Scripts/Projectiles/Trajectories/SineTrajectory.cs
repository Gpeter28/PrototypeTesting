using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class SineTrajectory : IProjectileTrajectory
    {
        readonly float amplitude;
        readonly float frequency;
        public SineTrajectory(float amplitude, float frequency)
        {
            this.amplitude = amplitude;
            this.frequency = frequency;
        }

        public Vector2 NextPosition(ProjectileContext context, ProjectileState state, float deltaTime)
        {
            float age = state.Age + deltaTime;
            Vector2 lateral = new Vector2(-state.InitialDirection.y, state.InitialDirection.x);
            return state.Origin + state.InitialDirection * context.Speed * age + lateral * (amplitude * Mathf.Sin(age * frequency * 2 * Mathf.PI));
        }
    }
}
