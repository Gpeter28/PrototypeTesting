using UnityEditor;
using UnityEngine;
using Peter28.System.UpgradeTreeSystem;
using UnityEngine.UIElements;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class VerifyFishingSystem
    {
        [MenuItem("Tools/Peter28/Fishing/Verify rules")]
        public static void VerifyMenu()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            FishingBalance balance = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<FishingBalance>(FishingDemoBuilder.Root + "/Data/FishingBalance.asset"));
            try
            {
                balance.UpgradeTree = null;
                return RunLegacyRules(balance);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(balance);
            }
        }

        private static string RunLegacyRules(FishingBalance balance)
        {
            Require(balance != null && balance.Species.Length == 6, "Six configured species");
            FishingProgress progress = new FishingProgress();
            FishingSession session = new FishingSession(balance, progress);
            Require(!session.Buy(FishingUpgrade.Speed), "Cannot spend coins that do not exist");
            Require(session.Cast() && !session.Cast(), "Only one active cast");
            session.Tick(10f, true);
            Require(session.Energy == balance.EnergyPerBait, "Casting does not consume energy");
            session.LandHook();
            session.Tick(1f, false);
            Require(Mathf.Approximately(session.Energy, balance.EnergyPerBait - balance.PassiveDrain), "Passive drain");
            float energy = session.Energy;
            session.Tick(1f, true);
            Require(Mathf.Abs(energy - session.Energy - balance.PassiveDrain - balance.LuringDrain) < 0.001f, "Held input drain");
            Require(!session.Buy(FishingUpgrade.Speed), "Upgrades locked during trip");
            energy = session.Energy;
            Require(session.Catch(0, false), "Catch succeeds");
            Require(Mathf.Abs(energy - session.Energy - balance.Species[0].BiteEnergy) < 0.001f, "Bite energy");
            Require(progress.Coins == 0 && session.HaulValue == balance.Species[0].Value, "Unsold haul is not spendable");
            Require(session.ReplaceBait() && session.SpareBaits == 1, "Early replacement spends a spare");
            Require(!session.ReplaceBait(), "Full bait cannot waste a spare");
            session.Tick(10000f, false);
            Require(session.Energy == 0f && session.Phase == FishingPhase.Fishing, "Wait for manual replacement while spares remain");
            Require(!session.Catch(0, false), "No catch without energy");
            Require(session.ReplaceBait() && session.SpareBaits == 0, "Last spare available");
            session.Tick(10000f, false);
            Require(session.Phase == FishingPhase.Results, "Final energy depletion ends trip");
            Require(progress.Coins == balance.Species[0].Value && progress.CompletedTrips == 1, "Automatic payout");
            Require(!session.Finish("Duplicate") && progress.CompletedTrips == 1, "Settlement is idempotent");
            Require(session.Cast(), "Repeatable loop");
            Require(session.FishCount == 0 && session.HaulValue == 0 && session.CatchCounts[0] == 0, "Fresh trip clears haul");
            session.LandHook();
            session.Catch(2, true);
            Require(session.HelperFishCount == 1 && session.CatchCounts[2] == 1, "Helper shares catch accounting");
            Require(session.Finish("Manual"), "Manual exit");
            Require(progress.Coins == balance.Species[0].Value + balance.Species[2].Value, "Manual payout");
            progress.Coins = 100000;
            for (int index = 0; index < 4; index++)
            {
                FishingUpgrade upgrade = (FishingUpgrade)index;
                int maximum = balance.MaximumLevel(upgrade);
                for (int level = 0; level < maximum; level++)
                {
                    int coins = progress.Coins;
                    int cost = balance.UpgradeCost(upgrade, level);
                    Require(session.Buy(upgrade), "Buy upgrade " + index);
                    Require(progress.Coins == coins - cost && progress.Levels[index] == level + 1, "Exact upgrade price");
                }
                Require(!session.Buy(upgrade), "Upgrade cap");
            }
            session.Cast();
            session.LandHook();
            energy = session.Energy;
            session.Catch(0, false);
            Require(Mathf.Abs(energy - session.Energy - balance.Species[0].BiteEnergy * balance.EnergyMultiplier(8)) < 0.001f, "Efficiency changes actual cost");
            Require(balance.CatchSpeed(8) > balance.CatchSpeed(0) && balance.Radius(8) > balance.Radius(0), "Speed and radius growth");
            FishingProgress clone = JsonUtility.FromJson<FishingProgress>(JsonUtility.ToJson(progress));
            clone.Normalize();
            Require(clone.Coins == progress.Coins && clone.Levels[2] == 3, "Save serialization round trip");
            clone.Levels = null;
            clone.Coins = -10;
            clone.Normalize();
            Require(clone.Levels.Length == 4 && clone.Coins == 0, "Damaged save normalization");
            return "PASS: casting, passive/held/bite drain, manual spare replacement, exhaustion, manual exit, one-time payout, replay, all four upgrades and caps, helper accounting, save serialization.";
        }

        public static string RunPlayIntegration()
        {
            Require(EditorApplication.isPlaying, "Play Mode required");
            FishingGame game = UnityEngine.Object.FindFirstObjectByType<FishingGame>();
            Require(game != null && game.Session != null, "Scene initialized");
            string oldSave = PlayerPrefs.GetString(FishingProgress.SaveKey, "");
            bool hadSave = PlayerPrefs.HasKey(FishingProgress.SaveKey);
            bool wasGuided = game.Tutorial.Guide.IsActive;
            string originalProgress = JsonUtility.ToJson(game.Progress);
            try
            {
                game.Tutorial.Guide.Cancel();
                game.Progress.Levels = new int[4];
                game.Progress.UpgradeState.Ranks.Clear();
                game.Progress.UpgradeState.StoryChapter = 1;
                game.UpgradeScreen.Close();
                if (game.Town != null)
                {
                    game.Town.Player.localPosition = new Vector3(game.Town.DockX, game.Town.GroundY, 0f);
                }
                UnityEngine.EventSystems.PointerEventData pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                GameObject startControl = game.Town == null ? game.Hud.StartButton.gameObject : game.Town.Hud.InteractButton.gameObject;
                UnityEngine.EventSystems.ExecuteEvents.Execute(startControl, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                Require(game.Session.Phase == FishingPhase.Casting, "Start button click reaches controller");
                game.Session.LandHook();
                FishingFishView[] fish = UnityEngine.Object.FindObjectsByType<FishingFishView>(FindObjectsSortMode.None);
                Require(fish.Length == game.Balance.FishPopulation, "Fish population spawned");
                FishingFishView target = fish[0];
                Vector3 position = new Vector3(0f, -1f, 0f);
                game.World.PlayerHook.transform.position = position;
                for (int i = 0; i < fish.Length; i++)
                {
                    fish[i].transform.position = new Vector3(12f, -5f, 0f);
                }
                target.transform.position = position + Vector3.right * 0.3f;
                var workHook = typeof(FishingGame).GetMethod("WorkHook", global::System.Reflection.BindingFlags.NonPublic | global::System.Reflection.BindingFlags.Instance);
                for (int frame = 0; frame < 180 && game.Session.FishCount == 0; frame++)
                {
                    target.Swim(1f / 60f);
                    workHook.Invoke(game, new object[]
                    {
                        0, game.World.PlayerHook, 1f / 60f, 1f
                    });
                }
                Require(game.Session.FishCount == 1 && !target.Available, "Live attraction fills bite progress and captures fish");
                target.Swim(7f);
                Require(target.Available, "Caught fish respawns");
                game.Hud.BaitButton.onClick.Invoke();
                Require(game.Session.SpareBaits == 1 && Mathf.Approximately(game.Session.Energy, game.Balance.EnergyPerBait), "Replace button restores bait");
                target.transform.position = position;
                game.World.HelperHooks[0].transform.position = position;
                for (int frame = 0; frame < 240 && game.Session.HelperFishCount == 0; frame++)
                {
                    target.Swim(1f / 60f);
                    workHook.Invoke(game, new object[]
                    {
                        1, game.World.HelperHooks[0], 1f / 60f, 0.65f
                    });
                }
                Require(game.Session.HelperFishCount == 1, "Automatic hook catches with shared energy");
                int wallet = game.Progress.Coins;
                game.Hud.ReelButton.onClick.Invoke();
                Require(game.Session.Phase == FishingPhase.Results && game.Progress.Coins == wallet + game.Session.HaulValue, "Reel button settles the haul");
                Require(FishingProgress.Load().Coins == game.Progress.Coins, "Settlement persists to disk");
                game.Progress.Coins = 10000;
                if (game.Town != null)
                {
                    game.Town.Player.localPosition = new Vector3(game.Town.WorkshopX, game.Town.GroundY, 0f);
                }
                game.Hud.TreeButton.onClick.Invoke();
                Require(game.UpgradeScreen.IsOpen && !game.Hud.GetComponent<Canvas>().enabled, "Tree entry opens actual screen");
                string[] nodes =
                {
                    "efficient_hook", "fast_reel", "helper_one", "scent_cloud"
                };
                foreach (string id in nodes)
                {
                    game.UpgradeScreen.Graph.SelectNode(id);
                    Button buy = game.UpgradeScreen.GetComponent<UIDocument>().rootVisualElement.Q<Button>(className: "tree-purchase");
                    using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
                    {
                        submit.target = buy;
                        buy.SendEvent(submit);
                    }
                    Require(game.Progress.UpgradeState.Level(id) == 1, "Node purchase button connected " + id);
                }
                Require(FishingProgress.Load().UpgradeState.Level("helper_one") == 1, "Node ranks persist to disk");
                game.ReachStoryChapter(3);
                game.ReachStoryChapter(1);
                game.CompleteStoryFlag("verification_letter");
                game.CompleteStoryFlag("verification_letter");
                FishingProgress loaded = FishingProgress.Load();
                Require(loaded.UpgradeState.StoryChapter == 3 && loaded.UpgradeState.StoryFlags.Contains("verification_letter"), "Story hooks persist and chapters never regress");
                game.UpgradeScreen.Close();
                bool expectedFishingHud = game.Town == null;
                Require(!game.UpgradeScreen.IsOpen && game.Hud.GetComponent<Canvas>().enabled == expectedFishingHud, "Closing tree restores the current location HUD");
                if (game.Town != null)
                {
                    Require(game.Town.Hud.GetComponent<Canvas>().enabled, "Town HUD restored");
                    game.Town.Player.localPosition = new Vector3(game.Town.DockX, game.Town.GroundY, 0f);
                }
                game.StartTrip();
                game.UpgradeScreen.Open(game);
                Require(!game.UpgradeScreen.IsOpen && !game.BuyUpgradeNode("fast_reel"), "Fishing blocks both tree screen and purchases");
                game.ReelIn();
                Require(game.World.WorldCamera.orthographic && Mathf.Approximately(game.World.WorldCamera.WorldToViewportPoint(new Vector3(0f, FishingWorldView.Waterline, 0f)).y, 0.8f), "20 percent shore / 80 percent underwater");
                return "PASS: scene, live catch/respawn, replacement, helper, settlement, tree entry, four real UITK purchase buttons, story hooks, save persistence, fishing purchase gate and 20/80 camera split. Player save restored.";
            }
            finally
            {
                JsonUtility.FromJsonOverwrite(originalProgress, game.Progress);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(game.Progress.UpgradeState), game.Session.Upgrades.State);
                game.Progress.UpgradeState = game.Session.Upgrades.State;
                game.UpgradeScreen.Close();
                if (hadSave)
                {
                    PlayerPrefs.SetString(FishingProgress.SaveKey, oldSave);
                }
                else
                {
                    PlayerPrefs.DeleteKey(FishingProgress.SaveKey);
                }
                PlayerPrefs.Save();
                if (wasGuided)
                {
                    game.Tutorial.Guide.Begin();
                }
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new global::System.InvalidOperationException("Fishing verification failed: " + message);
            }
        }
    }
}
