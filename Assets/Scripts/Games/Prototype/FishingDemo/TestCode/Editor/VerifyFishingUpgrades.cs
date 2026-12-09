using UnityEditor;
using UnityEngine;
using Peter28.System.UpgradeTreeSystem;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class VerifyFishingUpgrades
    {
        [MenuItem("Tools/Peter28/Fishing/验证节点升级效果")]
        public static void VerifyMenu()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            FishingBalance balance = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<FishingBalance>(FishingDemoBuilder.Root + "/Data/FishingBalance.asset"));
            try
            {
                FishingProgress progress = new FishingProgress
                {
                    Coins = 10000,
                    TotalFish = 20
                };
                FishingSession session = new FishingSession(balance, progress);
                Require(session.Upgrades.ValidationErrors.Count == 0 && balance.UpgradeTree.Find("fish_school") != null, "Valid graph with fish population branch");
                Require(!session.Buy(FishingUpgrade.Speed), "Legacy purchase cannot bypass node tree");
                string[] ids =
                {
                    "efficient_hook", "fast_reel", "helper_one", "scent_cloud", "rich_bait", "spare_case"
                };
                foreach (string id in ids)
                {
                    Require(session.BuyNode(id, out _), "Buy effect node " + id);
                }
                Require(Mathf.Approximately(session.CatchSpeed, 1.22f), "Node changes real catch speed");
                Require(Mathf.Approximately(session.CatchRadius, balance.BaseRadius + 0.3f), "Node changes real catch radius");
                Require(session.HelperCount == 1, "Node activates a helper");
                Require(session.MaximumEnergy == balance.EnergyPerBait + 15f, "Node changes energy capacity");
                Require(session.StartingBaits == balance.SpareBaits + 1, "Node changes spare bait count");
                session.Cast();
                Require(session.Energy == session.MaximumEnergy && session.SpareBaits == session.StartingBaits, "Cast uses upgraded resources");
                int wallet = progress.Coins;
                Require(!session.BuyNode("fast_reel", out _) && progress.Coins == wallet, "Active trip blocks purchase without spending");
                session.LandHook();
                float before = session.Energy;
                session.Catch(0, false);
                Require(Mathf.Abs(before - session.Energy - balance.Species[0].BiteEnergy * 0.88f) < 0.001f, "Node reduces actual bite energy");
                Require(session.ReplaceBait() && session.Energy == session.MaximumEnergy, "Replacement respects upgraded capacity");
                session.Finish("Verification");
                Require(progress.UpgradeState.Counter("total_fish") == 21 && progress.UpgradeState.Counter("completed_trips") == 1, "Settlement updates unlock counters");
                while (progress.CompletedTrips < balance.ChapterTwoTrips)
                {
                    session.Cast();
                    session.Finish("Verification");
                }
                Require(progress.UpgradeState.StoryChapter == 2 && session.BuyNode("helper_two", out _), "Demo chapter milestone unlocks second helper");
                Require(!session.BuyNode("helper_three", out _), "Chapter three helper stays locked");
                balance.AdvanceDemoChapters = false;
                progress.CompletedTrips = balance.ChapterThreeTrips;
                session.Cast();
                session.Finish("Verification");
                Require(progress.UpgradeState.StoryChapter == 2, "Demo chapter simulation can be disabled");
                progress.UpgradeState.StoryChapter = 3;
                Require(session.BuyNode("helper_three", out _) && session.HelperCount == 3, "External story chapter unlocks third helper");
                FishingProgress restored = JsonUtility.FromJson<FishingProgress>(JsonUtility.ToJson(progress));
                FishingSession reloaded = new FishingSession(balance, restored);
                Require(reloaded.HelperCount == 3 && reloaded.StartingBaits == session.StartingBaits && restored.Coins == progress.Coins, "All gameplay benefits survive save reload");
                FishingProgress legacy = JsonUtility.FromJson<FishingProgress>("{\"Coins\":100,\"Levels\":[2,2,1,2]}");
                FishingSession legacySession = new FishingSession(balance, legacy);
                Require(Mathf.Approximately(legacySession.CatchSpeed, 1.44f) && legacySession.HelperCount == 1, "Old saves retain already purchased bonuses");
                Require(legacySession.BuyNode("fast_reel", out _) && Mathf.Approximately(legacySession.CatchSpeed, 1.66f), "New tree adds to legacy bonuses");
                return "PASS: valid graph, equipment effects applied to gameplay, resource replacement, atomic trip gate, counters, demo/external chapters, all helpers, reload and legacy saves.";
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(balance);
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
