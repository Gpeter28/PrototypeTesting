using UnityEngine;
using Peter28.System.UpgradeTreeSystem;

namespace Peter28.Games.Prototype.FishingDemo
{
    [CreateAssetMenu(menuName = "Peter28/Fishing/Balance")]
    public sealed class FishingBalance : ScriptableObject
    {
        [Header("每轮资源")]
        [Min(1f)] public float EnergyPerBait = 100f;
        [Min(0)] public int SpareBaits = 2;
        [Min(0f)] public float PassiveDrain = 0.7f;
        [Min(0f)] public float LuringDrain = 1.6f;
        [Min(0.1f)] public float BaseRadius = 1.9f;
        [Min(1)] public int FishPopulation = 34;
        public FishSpecies[] Species;
        [Header("节点升级与演示章节")]
        public UpgradeTreeAsset UpgradeTree;
        public bool AdvanceDemoChapters = true;
        [Min(1)] public int ChapterTwoTrips = 3;
        [Min(1)] public int ChapterThreeTrips = 8;

        public int UpgradeCost(FishingUpgrade upgrade, int level)
        {
            int baseCost = upgrade == FishingUpgrade.Helpers ? 100 : 45;
            return Mathf.CeilToInt(baseCost * Mathf.Pow(1.65f, Mathf.Clamp(level, 0, 8)));
        }

        public int MaximumLevel(FishingUpgrade upgrade)
        {
            return upgrade == FishingUpgrade.Helpers ? 3 : 8;
        }

        public float EnergyMultiplier(float level)
        {
            return Mathf.Pow(0.88f, level);
        }

        public float CatchSpeed(float level)
        {
            return 1f + level * 0.22f;
        }

        public float Radius(float level)
        {
            return BaseRadius + level * 0.3f;
        }
    }
}
