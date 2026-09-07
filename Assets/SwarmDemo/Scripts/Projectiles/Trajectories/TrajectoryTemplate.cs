using UnityEngine;

namespace SwarmDemo
{
    public abstract class TrajectoryTemplate : ScriptableObject
    {
        public abstract IProjectileTrajectory CreateTrajectory();
    }
}
