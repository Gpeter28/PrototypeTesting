using Peter28.System.UpgradeTreeSystem;
using UnityEngine;

namespace Peter28.System.SpaceIncremental
{
    public readonly struct SpaceStatsSnapshot
    {
        public float MaxFuel { get; }
        public float MaxHull { get; }
        public int CargoCapacity { get; }
        public float Damage { get; }
        public float FireInterval { get; }
        public int DroneCount { get; }
        public float SalvageMultiplier { get; }

        public SpaceStatsSnapshot(SpaceBalance balance, UpgradeTreeRules rules)
        {
            MaxFuel = Mathf.Clamp(balance.FuelSeconds + rules.Effect("fuel") * 10f, 1f, 86400f);
            MaxHull = Mathf.Clamp(balance.BaseHull + rules.Effect("hull") * 20f, 1f, 1000000f);
            CargoCapacity = Mathf.FloorToInt(Mathf.Clamp(balance.BaseCargoCapacity + rules.Effect("cargo") * 8f, 1f, 1000000f));
            Damage = Mathf.Clamp(balance.BaseDamage + rules.Effect("damage") * 4f, 1f, 1000000f);
            float divisor = Mathf.Max(0.1f, 1f + rules.Effect("fireRate") * 0.15f);
            FireInterval = Mathf.Clamp(balance.BaseFireInterval / divisor, 0.02f, 1000f);
            DroneCount = Mathf.FloorToInt(Mathf.Clamp(rules.Effect("drones"), 0f, 3f));
            SalvageMultiplier = Mathf.Clamp(1f + rules.Effect("salvage") * 0.15f, 0f, 1000000f);
        }
    }
}
