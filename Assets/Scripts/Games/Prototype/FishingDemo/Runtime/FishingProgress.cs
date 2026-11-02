using UnityEngine;
using Peter28.System.UpgradeTreeSystem;

namespace Peter28.Games.Prototype.FishingDemo
{
    [global::System.Serializable]
    public sealed class FishingProgress
    {
        public const string SaveKey = "Peter28.FishingSystem.Progress.v1";
        public int Coins;
        public int TotalFish;
        public int CompletedTrips;
        public int BestHaul;
        public int[] Levels = new int[4];
        public UpgradeTreeState UpgradeState = new UpgradeTreeState();

        public static FishingProgress Load()
        {
            FishingProgress progress = null;
            try
            {
                progress = JsonUtility.FromJson<FishingProgress>(PlayerPrefs.GetString(SaveKey, "{}"));
            }
            catch (global::System.ArgumentException)
            {
                Debug.LogWarning("钓鱼存档无法读取，本次使用新进度。");
            }
            if (progress == null)
            {
                progress = new FishingProgress();
            }
            progress.Normalize();
            return progress;
        }

        public void Normalize()
        {
            Coins = Mathf.Clamp(Coins, 0, 100000000);
            TotalFish = Mathf.Max(0, TotalFish);
            CompletedTrips = Mathf.Max(0, CompletedTrips);
            BestHaul = Mathf.Max(0, BestHaul);
            if (Levels == null || Levels.Length != 4)
            {
                Levels = new int[4];
            }
            for (int i = 0; i < Levels.Length; i++)
            {
                Levels[i] = Mathf.Clamp(Levels[i], 0, i == 2 ? 3 : 8);
            }
            UpgradeState = UpgradeState ?? new UpgradeTreeState();
            UpgradeState.Normalize();
            UpdateUpgradeCounters();
        }

        public void UpdateUpgradeCounters()
        {
            UpgradeState.SetCounter("total_fish", TotalFish);
            UpgradeState.SetCounter("completed_trips", CompletedTrips);
            UpgradeState.SetCounter("best_haul", BestHaul);
        }

        public void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
