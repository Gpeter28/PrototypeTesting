using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    [CreateAssetMenu(menuName = "Swarm Demo/Trajectory/Straight")]
    public sealed class StraightTrajectoryTemplate : TrajectoryTemplate
    {
        public override IProjectileTrajectory CreateTrajectory()
        {
            return new StraightTrajectory();
        }
    }
}
