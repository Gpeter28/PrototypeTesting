using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    [CreateAssetMenu(menuName = "Swarm Demo/Weapon")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [Min(0)]
        public float damage = 14;
        [Min(.01f)]
        public float fireInterval = .42f;
        [Tooltip("目标搜索距离，与子弹实际飞行距离独立。")]
        [Min(0)]
        public float range = 16;
        public ProjectileDefinition projectile;
    }
}
