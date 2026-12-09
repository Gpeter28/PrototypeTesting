using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class VerifyFishingPopulation
    {
        [MenuItem("Tools/Peter28/Fishing/验证鱼群成长")]
        public static void VerifyMenu()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            FishingBalance balance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<FishingBalance>(FishingDemoBuilder.Root + "/Data/FishingBalance.asset"));
            balance.UpgradeTree = Object.Instantiate(balance.UpgradeTree);
            try
            {
                FishingProgress progress = new FishingProgress
                {
                    Coins = 10000
                };
                FishingSession session = new FishingSession(balance, progress);
                int initial = balance.FishPopulation;
                Require(session.FishPopulation == initial, "New save uses the configured starting stock");
                int count = balance.UpgradeTree.Nodes.Count;
                string original = JsonUtility.ToJson(balance.UpgradeTree);
                FishingUpgradeDemoBuilder.AddPopulationBranch(balance.UpgradeTree);
                Require(count == balance.UpgradeTree.Nodes.Count && original == JsonUtility.ToJson(balance.UpgradeTree), "Installing growth twice preserves existing nodes and designer edits");
                for (int level = 0; level < 3; level++)
                {
                    int price = balance.UpgradeTree.Find("fish_school").Price(level);
                    int wallet = progress.Coins;
                    Require(session.BuyNode("fish_school", out _), "Buy early population tier");
                    Require(progress.Coins == wallet - price && session.FishPopulation == initial + (level + 1) * 6, "Price and actual population match the purchased rank");
                }
                int blockedWallet = progress.Coins;
                Require(!session.BuyNode("fish_school", out _) && !session.BuyNode("fish_migration", out _) && progress.Coins == blockedWallet, "Max rank and chapter gate do not charge coins");
                for (int i = 0; i < 3; i++)
                {
                    Require(session.BuyNode("living_water", out _), "Buy restock speed");
                }
                Require(Mathf.Approximately(session.RestockSpeed, 1.75f), "Restock increases to 1.75x");
                session.Cast();
                Require(!session.BuyNode("fish_migration", out _), "No population purchase during a trip");
                session.LandHook();
                session.Catch(0, false);
                session.Tick(30f, false);
                Require(Mathf.Approximately(session.GoldPerMinute, balance.Species[0].Value * 2f), "Income rate uses actual catch value and fishing time");
                session.Finish("Verification");
                progress.UpgradeState.StoryChapter = 2;
                for (int i = 0; i < 3; i++)
                {
                    Require(session.BuyNode("fish_migration", out _), "Buy chapter two population");
                }
                Require(session.FishPopulation == initial + 48, "Second population milestone");
                Require(!session.BuyNode("abundant_bay", out _), "Third chapter remains locked");
                progress.UpgradeState.StoryChapter = 3;
                for (int i = 0; i < 2; i++)
                {
                    Require(session.BuyNode("abundant_bay", out _), "Buy chapter three population");
                }
                Require(session.FishPopulation == initial + 78, "Final population milestone");
                FishingProgress restored = JsonUtility.FromJson<FishingProgress>(JsonUtility.ToJson(progress));
                FishingSession reloaded = new FishingSession(balance, restored);
                Require(reloaded.FishPopulation == session.FishPopulation && reloaded.RestockSpeed == session.RestockSpeed, "Population and restock survive save reload");
                balance.UpgradeTree.Find("abundant_bay").Effects[0].Amount = 10000f;
                Require(reloaded.FishPopulation == balance.MaximumFishPopulation, "Designer values respect the population safety cap");
                FishingProgress legacy = JsonUtility.FromJson<FishingProgress>("{\"Coins\":172,\"Levels\":[1,1,0,1]}");
                FishingSession migrated = new FishingSession(balance, legacy);
                Require(migrated.FishPopulation == initial && legacy.Coins == 172, "Legacy progress and coins are retained");
                return "PASS: population milestones, exact prices, chapter/rank/trip gates, restock speed, real income rate, save reload, legacy progress, safety cap and idempotent designer-safe installation.";
            }
            finally
            {
                Object.DestroyImmediate(balance.UpgradeTree);
                Object.DestroyImmediate(balance);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new global::System.InvalidOperationException(message);
            }
        }
    }
}
