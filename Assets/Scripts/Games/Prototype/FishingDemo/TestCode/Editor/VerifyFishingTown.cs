using global::System;
using global::System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class VerifyFishingTown
    {
        [MenuItem("Tools/Peter28/Fishing/验证小镇往返（Play）")]
        public static void VerifyMenu()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            Require(EditorApplication.isPlaying, "Open FishingDemo in Play Mode first");
            FishingGame game = UnityEngine.Object.FindFirstObjectByType<FishingGame>();
            Require(game != null && game.Town != null && game.Town.IsVisible, "Start in the town");
            FishingTown town = game.Town;
            string saved = PlayerPrefs.GetString(FishingProgress.SaveKey);
            bool hadSave = PlayerPrefs.HasKey(FishingProgress.SaveKey);
            bool wasGuided = game.Tutorial.Guide.IsActive;
            string original = JsonUtility.ToJson(game.Progress);
            bool wasEnabled = game.enabled;
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            UnityEngine.Random.State random = UnityEngine.Random.state;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            game.enabled = false;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            try
            {
                game.Tutorial.Guide.Cancel();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                game.Progress.Coins = 10000;
                game.Progress.UpgradeState.Ranks.Clear();
                game.Progress.UpgradeState.StoryChapter = 1;
                float energy = game.Session.Energy;
                float elapsed = game.Session.Elapsed;
                int sceneryCount = town.GetComponentsInChildren<Transform>(true).Length;
                Require(town.TownCamera.enabled && !game.World.WorldCamera.enabled, "Town camera is active");
                Require(town.Hud.GetComponent<Canvas>().enabled && !game.Hud.GetComponent<Canvas>().enabled, "Only town HUD is active");
                Require(!game.BuyUpgradeNode("fish_school"), "Upgrade cannot be bought in the street");
                float start = town.Player.localPosition.x;
                Input(keyboard, Key.A);
                town.Tick(0.25f);
                Require(town.Player.localPosition.x < start && town.PlayerBody.flipX, "A moves left and faces left");
                Input(keyboard, Key.RightArrow);
                town.Tick(0.5f);
                Require(town.Player.localPosition.x > start && !town.PlayerBody.flipX, "Arrow moves right and faces right");
                town.Tick(20f);
                Require(Mathf.Approximately(town.Player.localPosition.x, town.WalkLimits.y), "Right boundary");
                Input(keyboard, Key.LeftArrow);
                town.Tick(20f);
                Require(Mathf.Approximately(town.Player.localPosition.x, town.WalkLimits.x), "Left boundary");
                Input(keyboard);
                town.WalkTo(-2f);
                town.Tick(0.12f);
                Sprite firstFrame = town.PlayerBody.sprite;
                town.Tick(0.12f);
                Require(town.PlayerBody.sprite != firstFrame, "Walk animation advances");
                town.StopWalking();
                Vector3 point = town.Scenery.transform.TransformPoint(new Vector3(-1f, town.GroundY, 0f));
                Vector2 screen = town.TownCamera.WorldToScreenPoint(point);
                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = screen
                }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
                InputSystem.Update();
                UnityEngine.EventSystems.EventSystem.current.currentInputModule.Process();
                town.Tick(0.01f);
                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = screen
                });
                InputSystem.Update();
                Advance(town, 5f);
                Require(Mathf.Abs(town.Player.localPosition.x + 1f) < 0.05f, "Clicking the ground walks to that point");
                town.Hud.WorkshopButton.onClick.Invoke();
                Advance(town, 4f);
                Require(town.AtWorkshop && game.UpgradeScreen.IsOpen, "Workshop button walks to the shop and opens the tree");
                Require(!town.Hud.GetComponent<Canvas>().enabled, "Tree hides town controls");
                float workshopPosition = town.Player.localPosition.x;
                Input(keyboard, Key.D, Key.Space);
                town.Tick(2f);
                Require(town.Player.localPosition.x == workshopPosition && game.Session.Phase == FishingPhase.Harbor, "Tree consumes movement and casting shortcuts");
                Input(keyboard);
                game.UpgradeScreen.Graph.SelectNode("fish_school");
                Button purchase = game.UpgradeScreen.GetComponent<UIDocument>().rootVisualElement.Q<Button>(className: "tree-purchase");
                int price = game.Balance.UpgradeTree.Find("fish_school").Price(0);
                using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
                {
                    submit.target = purchase;
                    purchase.SendEvent(submit);
                }
                Require(game.Progress.Coins == 10000 - price && game.ActiveFishPopulation == game.Balance.FishPopulation + 6, "Town purchase spends exact coins and grows actual fish population");
                Require(FishingProgress.Load().UpgradeState.Level("fish_school") == 1, "Workshop rank is saved");
                Input(keyboard, Key.Escape);
                town.Tick(0.01f);
                Input(keyboard);
                Require(!game.UpgradeScreen.IsOpen && town.Hud.GetComponent<Canvas>().enabled && !game.Hud.GetComponent<Canvas>().enabled, "Escape returns to the same town location");
                Require(game.Session.Energy == energy && game.Session.Elapsed == elapsed, "Town and shop do not spend fishing energy or time");
                Input(keyboard, Key.Space);
                town.Tick(0.01f);
                Input(keyboard);
                Advance(town, 5f);
                Require(game.Session.Phase == FishingPhase.Casting && !town.IsVisible && game.World.WorldCamera.enabled && !town.TownCamera.enabled, "Space walks to the dock and starts fishing");
                Require(!town.Hud.GetComponent<Canvas>().enabled && game.Hud.GetComponent<Canvas>().enabled, "Fishing controls restored");
                game.Session.LandHook();
                Require(game.Session.Catch(0, false), "Catch after leaving the town");
                int wallet = game.Progress.Coins;
                int value = game.Session.HaulValue;
                game.ReelIn();
                Require(town.IsVisible && town.AtDock && game.Session.Phase == FishingPhase.Results, "Reeling returns to the dock");
                Require(game.Progress.Coins == wallet + value && town.Hud.ReceiptText.text.Contains(value.ToString()), "Receipt and wallet use the actual payout");
                game.ReelIn();
                Require(game.Progress.Coins == wallet + value, "Town return does not settle twice");
                town.Interact();
                Require(game.Session.Phase == FishingPhase.Casting && game.AvailableFishCount == game.Session.FishPopulation, "E at the dock replays with upgraded fish stock");
                game.Session.LandHook();
                while (game.Session.Phase == FishingPhase.Fishing)
                {
                    game.Session.Tick(10000f, false);
                    game.Session.ReplaceBait();
                }
                MethodInfo update = typeof(FishingGame).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
                MethodInfo focus = typeof(FishingGame).GetMethod("OnApplicationFocus", BindingFlags.NonPublic | BindingFlags.Instance);
                focus.Invoke(game, new object[]
                {
                    true
                });
                update.Invoke(game, null);
                Require(town.IsVisible && game.Session.Phase == FishingPhase.Results, "Exhaustion also returns to town");
                town.VisitWorkshop();
                Advance(town, 5f);
                Require(game.UpgradeScreen.IsOpen && game.Progress.UpgradeState.Level("fish_school") == 1, "Repeated town and fishing loop retains upgrades");
                game.UpgradeScreen.Close();
                Require(town.GetComponentsInChildren<Transform>(true).Length == sceneryCount, "Town loops do not duplicate scenery or UI");
                return "PASS: A/D and arrows, facing/walk frames, bounds, mouse ground movement, workshop button and real UITK purchase/save, modal input isolation, dock shortcut, catch/manual settlement/receipt, replay with upgrades, exhaustion return and stable object count. Original save restored.";
            }
            finally
            {
                game.UpgradeScreen.Close();
                town.StopWalking();
                JsonUtility.FromJsonOverwrite(original, game.Progress);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(game.Progress.UpgradeState), game.Session.Upgrades.State);
                game.Progress.UpgradeState = game.Session.Upgrades.State;
                if (hadSave)
                {
                    PlayerPrefs.SetString(FishingProgress.SaveKey, saved);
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
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                UnityEngine.Random.state = random;
                game.enabled = wasEnabled;
            }
        }

        private static void Input(Keyboard keyboard, params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            InputSystem.Update();
        }

        private static void Advance(FishingTown town, float seconds)
        {
            for (int i = 0; i < Mathf.CeilToInt(seconds * 60f) && town.IsVisible; i++)
            {
                town.Tick(1f / 60f);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("Town verification failed: " + message);
            }
        }
    }
}
