using UnityEngine;

namespace Peter28.System.SpaceIncremental
{
    [CreateAssetMenu(menuName = "Peter28/Space Incremental/Balance")]
    public sealed class SpaceBalance : ScriptableObject
    {
        [Min(1f)] public float FuelSeconds = 55f;
        [Min(1)] public int BaseCargoCapacity = 24;
        [Min(1f)] public float BaseHull = 100f;
        [Min(1f)] public float BaseDamage = 12f;
        [Min(0.02f)] public float BaseFireInterval = 0.28f;
        [Min(0.1f)] public float MoveSpeed = 9f;
        [Min(0.1f)] public float BulletSpeed = 32f;
        [Min(1f)] public float ArenaHalfExtent = 24f;
        [Min(1)] public int EnemyCap = 1200;
        [Min(0f)] public float SpawnPerSecond = 8f;

        public void Validate()
        {
            if (!Positive(FuelSeconds) || BaseCargoCapacity < 1 || !Positive(BaseHull)
                || !Positive(BaseDamage) || !Positive(BaseFireInterval) || !Positive(MoveSpeed)
                || !Positive(BulletSpeed) || !Positive(ArenaHalfExtent) || EnemyCap < 1
                || float.IsNaN(SpawnPerSecond) || float.IsInfinity(SpawnPerSecond) || SpawnPerSecond < 0f)
            {
                throw new global::System.ArgumentException("星际增量数值配置含无效值。");
            }
        }

        private static bool Positive(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;
        }
    }
}
