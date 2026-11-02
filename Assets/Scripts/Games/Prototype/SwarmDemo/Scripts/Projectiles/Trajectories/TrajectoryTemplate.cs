using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public abstract class TrajectoryTemplate : ScriptableObject
    {
        public abstract IProjectileTrajectory CreateTrajectory();
    }
}
