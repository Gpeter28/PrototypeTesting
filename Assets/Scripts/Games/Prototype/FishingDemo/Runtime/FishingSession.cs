using UnityEngine;
using Peter28.System.UpgradeTreeSystem;

namespace Peter28.Games.Prototype.FishingDemo
{
    // 纯玩法状态，不依赖鱼的渲染形式；2D Sprite 与 3D 模型共用此规则。
    public sealed class FishingSession
    {
        private readonly FishingBalance balance;
        private readonly FishingProgress progress;

        public FishingPhase Phase { get; private set; } = FishingPhase.Harbor;
        public float Energy { get; private set; }
        public int SpareBaits { get; private set; }
        public int HaulValue { get; private set; }
        public int FishCount { get; private set; }
        public int HelperFishCount { get; private set; }
        public float Elapsed { get; private set; }
        public int[] CatchCounts { get; private set; }
        public string EndReason { get; private set; } = "";
        public UpgradeTreeRules Upgrades { get; }

        public int FishPopulation
        {
            get
            {
                int maximum = Mathf.Clamp(balance.MaximumFishPopulation, 1, 240);
                return Mathf.Clamp(balance.FishPopulation + Mathf.FloorToInt(Effect("population")), 1, maximum);
            }
        }

        public float RestockSpeed
        {
            get
            {
                return Mathf.Clamp(1f + Effect("restock"), 1f, 5f);
            }
        }

        public float GoldPerMinute
        {
            get
            {
                return Elapsed >= 1f ? HaulValue * 60f / Elapsed : 0f;
            }
        }

        public float MaximumEnergy
        {
            get
            {
                return Mathf.Clamp(balance.EnergyPerBait + Effect("energy"), 1f, 10000f);
            }
        }

        public int StartingBaits
        {
            get
            {
                return Mathf.Clamp(balance.SpareBaits + Mathf.FloorToInt(Effect("bait")), 0, 20);
            }
        }

        public float CatchSpeed
        {
            get
            {
                return Mathf.Max(0.1f, balance.CatchSpeed(progress.Levels[1] + Effect("speed")));
            }
        }

        public float CatchRadius
        {
            get
            {
                return Mathf.Max(0.1f, balance.Radius(progress.Levels[3] + Effect("radius")));
            }
        }

        public int HelperCount
        {
            get
            {
                return Mathf.Clamp(progress.Levels[2] + Mathf.FloorToInt(Effect("helpers")), 0, 3);
            }
        }

        public FishingSession(FishingBalance settings, FishingProgress savedProgress)
        {
            balance = settings;
            progress = savedProgress;
            progress.Normalize();
            if (balance.UpgradeTree != null)
            {
                Upgrades = new UpgradeTreeRules(balance.UpgradeTree, progress.UpgradeState);
            }
            CatchCounts = new int[balance.Species.Length];
        }

        public bool Cast()
        {
            if (Phase != FishingPhase.Harbor && Phase != FishingPhase.Results)
            {
                return false;
            }
            Energy = MaximumEnergy;
            SpareBaits = StartingBaits;
            HaulValue = 0;
            FishCount = 0;
            HelperFishCount = 0;
            Elapsed = 0f;
            EndReason = "";
            global::System.Array.Clear(CatchCounts, 0, CatchCounts.Length);
            Phase = FishingPhase.Casting;
            return true;
        }

        public void LandHook()
        {
            if (Phase == FishingPhase.Casting)
            {
                Phase = FishingPhase.Fishing;
            }
        }

        public void Tick(float deltaTime, bool luring, bool spendEnergy = true)
        {
            if (Phase != FishingPhase.Fishing)
            {
                return;
            }
            float seconds = Mathf.Max(0f, deltaTime);
            Elapsed += seconds;
            if (spendEnergy)
            {
                Energy = Mathf.Max(0f, Energy - seconds * (balance.PassiveDrain + (luring ? balance.LuringDrain : 0f)));
            }
            CheckExhaustion();
        }

        public bool ReplaceBait()
        {
            if (Phase != FishingPhase.Fishing || SpareBaits <= 0 || Energy >= MaximumEnergy)
            {
                return false;
            }
            SpareBaits--;
            Energy = MaximumEnergy;
            return true;
        }

        public bool Catch(int speciesIndex, bool helper)
        {
            if (Phase != FishingPhase.Fishing || Energy <= 0f || speciesIndex < 0 || speciesIndex >= balance.Species.Length)
            {
                return false;
            }
            FishSpecies species = balance.Species[speciesIndex];
            // 余量不足一次咬钩时仍可钓起这条鱼，避免剩余少量能量造成死锁。
            Energy = Mathf.Max(0f, Energy - species.BiteEnergy * balance.EnergyMultiplier(progress.Levels[0] + Effect("efficiency")));
            HaulValue += species.Value;
            FishCount++;
            CatchCounts[speciesIndex]++;
            if (helper)
            {
                HelperFishCount++;
            }
            CheckExhaustion();
            return true;
        }

        public bool Finish(string reason)
        {
            if (Phase != FishingPhase.Fishing && Phase != FishingPhase.Casting)
            {
                return false;
            }
            EndReason = reason;
            Phase = FishingPhase.Results;
            progress.Coins += HaulValue;
            progress.TotalFish += FishCount;
            progress.CompletedTrips++;
            progress.BestHaul = Mathf.Max(progress.BestHaul, HaulValue);
            progress.UpdateUpgradeCounters();
            if (balance.AdvanceDemoChapters)
            {
                int chapter = progress.CompletedTrips >= balance.ChapterThreeTrips ? 3 : progress.CompletedTrips >= balance.ChapterTwoTrips ? 2 : 1;
                progress.UpgradeState.StoryChapter = Mathf.Max(progress.UpgradeState.StoryChapter, chapter);
            }
            return true;
        }

        public bool Buy(FishingUpgrade upgrade)
        {
            if (Upgrades != null)
            {
                return false;
            }
            if (Phase != FishingPhase.Harbor && Phase != FishingPhase.Results)
            {
                return false;
            }
            int index = (int)upgrade;
            if (index < 0 || index >= progress.Levels.Length)
            {
                return false;
            }
            int level = progress.Levels[index];
            int cost = balance.UpgradeCost(upgrade, level);
            if (level >= balance.MaximumLevel(upgrade) || progress.Coins < cost)
            {
                return false;
            }
            progress.Coins -= cost;
            progress.Levels[index]++;
            return true;
        }

        public bool BuyNode(string id, out string reason)
        {
            if (Phase != FishingPhase.Harbor && Phase != FishingPhase.Results)
            {
                reason = "请先收竿返回码头";
                return false;
            }
            if (Upgrades == null)
            {
                reason = "尚未配置升级树";
                return false;
            }
            return Upgrades.Buy(id, ref progress.Coins, out reason);
        }

        private float Effect(string stat)
        {
            return Upgrades == null ? 0f : Upgrades.Effect(stat);
        }

        public void ReturnToHarbor()
        {
            if (Phase == FishingPhase.Results)
            {
                Phase = FishingPhase.Harbor;
            }
        }

        private void CheckExhaustion()
        {
            if (Energy <= 0f && SpareBaits == 0)
            {
                Finish("鱼饵耗尽，满载归岸");
            }
        }
    }
}
