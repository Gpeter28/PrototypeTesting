using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    [CreateAssetMenu(menuName = "Swarm Demo/Projectile")]
    public sealed class ProjectileDefinition : ScriptableObject
    {
        [Min(.01f)]
        public float speed = 18;
        [Min(.01f)]
        public float lifetime = 2;
        [Tooltip("累计飞行距离，不是与出生点的直线距离。")]
        [Min(.01f)]
        public float maxDistance = 36;
        [Min(0)]
        public int pierce;
        public TrajectoryTemplate trajectory;
    }
}
