using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    [CreateAssetMenu(menuName = "Swarm Demo/Trajectory/Sine")]
    public sealed class SineTrajectoryTemplate : TrajectoryTemplate
    {
        [Min(0)]
        public float amplitude = .6f;
        [Min(0)]
        public float frequency = 2;
        public override IProjectileTrajectory CreateTrajectory()
        {
            return new SineTrajectory(amplitude, frequency);
        }
    }
}
