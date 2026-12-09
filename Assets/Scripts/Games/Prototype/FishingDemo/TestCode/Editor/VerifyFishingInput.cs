using global::System;
using global::System.Reflection;
using Peter28.Games.Prototype.FishingDemo;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class VerifyFishingInput
    {
        public static string Run()
        {
            FishingGame game = UnityEngine.Object.FindAnyObjectByType<FishingGame>();
            string saved = PlayerPrefs.GetString(FishingProgress.SaveKey, "{}");
            bool hadSave = PlayerPrefs.HasKey(FishingProgress.SaveKey);
            bool hadAutoBait = FishingProgress.Settings.Contains(FishingProgress.AutoBaitSetting);
            bool previousAutoBait = game.Progress.AutoReplaceBait;
            bool wasGuided = game.Tutorial.Guide.IsActive;
            string original = JsonUtility.ToJson(game.Progress);
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            MethodInfo focus = typeof(FishingGame).GetMethod("OnApplicationFocus", BindingFlags.Instance | BindingFlags.NonPublic);
            focus.Invoke(game, new object[]
            {
                true
            });
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            MethodInfo handle = typeof(FishingGame).GetMethod("HandleInput", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo tick = typeof(FishingGame).GetMethod("TickFishing", BindingFlags.Instance | BindingFlags.NonPublic);
            try
            {
                game.Tutorial.Guide.Cancel();
                if (game.Town != null)
                {
                    game.Town.Player.localPosition = new Vector3(game.Town.WorkshopX, game.Town.GroundY, 0f);
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.U));
                InputSystem.Update();
                Handle(game, handle);
                Require(game.UpgradeScreen.IsOpen, "U opens the upgrade tree");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                InputSystem.Update();
                Handle(game, handle);
                Require(game.Session.Phase == FishingPhase.Harbor, "Tree consumes fishing shortcuts");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                InputSystem.Update();
                Handle(game, handle);
                Require(!game.UpgradeScreen.IsOpen, "Escape closes tree without casting");
                if (game.Town != null)
                {
                    game.Town.Player.localPosition = new Vector3(game.Town.DockX, game.Town.GroundY, 0f);
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                InputSystem.Update();
                Handle(game, handle);
                Require(game.Session.Phase == FishingPhase.Casting, "Space starts casting");
                game.Session.LandHook();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                InputSystem.Update();
                Handle(game, handle);
                Require(game.ContinuousLure, "F enables continuous lure");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                InputSystem.Update();
                Handle(game, handle);
                Require(!game.ContinuousLure, "F disables continuous lure");
                game.Hud.MenuRoot.SetActive(false);
                game.Hud.RunRoot.SetActive(true);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                Vector3 position = new Vector3(0f, -1f, 0f);
                Vector2 screen = game.World.WorldCamera.WorldToScreenPoint(position);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                InputSystem.Update();
                InputState.Change(mouse.position, screen);
                UnityEngine.EventSystems.EventSystem.current.currentInputModule.Process();
                FishingFishView[] fish = UnityEngine.Object.FindObjectsByType<FishingFishView>();
                for (int i = 0; i < fish.Length; i++)
                {
                    fish[i].transform.position = new Vector3(12f, -5f, 0f);
                }
                fish[0].transform.position = position;
                fish[0].Attract(position, 0.2f, 1f);
                float bite = fish[0].BiteProgress;
                Require(!fish[0].Attract(position, 0.2f, 1f), "Two hooks cannot progress the same fish in one frame");
                fish[0].Swim(0.01f);
                fish[0].Swim(game.Balance.BiteGraceSeconds * 0.8f);
                Require(Mathf.Approximately(fish[0].BiteProgress, bite), "Brief release preserves bite progress");
                fish[0].Swim(game.Balance.BiteGraceSeconds + 0.5f);
                Require(fish[0].BiteProgress < bite, "Progress decays after grace");
                fish[0].transform.position = position;
                game.World.PlayerHook.transform.position = position + Vector3.left;
                for (int frame = 0; frame < 180 && game.Session.FishCount == 0; frame++)
                {
                    fish[0].Swim(0.02f);
                    tick.Invoke(game, new object[]
                    {
                        0.02f
                    });
                }
                Require(game.IsLuring, "Left mouse is read by the controller");
                Require(Vector3.Distance(game.World.PlayerHook.transform.position, position) < 0.1f, "Mouse position moves hook");
                Require(game.Session.FishCount == 1, "Held input catches a fish through TickFishing");
                float energyBeforeFocusLoss = game.Session.Energy;
                focus.Invoke(game, new object[]
                {
                    false
                });
                tick.Invoke(game, new object[]
                {
                    10f
                });
                Require(game.Session.Energy == energyBeforeFocusLoss && !game.IsLuring, "Focus loss pauses energy and attraction");
                focus.Invoke(game, new object[]
                {
                    true
                });
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                InputSystem.Update();
                Handle(game, handle);
                Require(game.Session.SpareBaits == 1, "Space replaces bait");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                InputSystem.Update();
                Handle(game, handle);
                Require(game.Session.Phase == FishingPhase.Results, "R reels in");
                game.StartTrip();
                game.Session.LandHook();
                game.Progress.AutoReplaceBait = false;
                MethodInfo assist = typeof(FishingGame).GetMethod("UpdateBaitAssist", BindingFlags.Instance | BindingFlags.NonPublic);
                game.Session.Tick(10000f, false);
                assist.Invoke(game, new object[]
                {
                    1f
                });
                int spares = game.Session.SpareBaits;
                Require(game.Session.Energy == 0f && spares == game.Session.StartingBaits, "Manual mode waits without wasting bait");
                game.Hud.AutoBaitButton.onClick.Invoke();
                Require(FishingProgress.Load().AutoReplaceBait, "Assist setting saved");
                assist.Invoke(game, new object[]
                {
                    game.Balance.AutoBaitDelay
                });
                Require(game.Session.Energy == game.Session.MaximumEnergy && game.Session.SpareBaits == spares - 1, "Auto mode consumes exactly one spare");
                while (game.Session.Phase == FishingPhase.Fishing)
                {
                    game.Session.Tick(10000f, false);
                    assist.Invoke(game, new object[]
                    {
                        game.Balance.AutoBaitDelay
                    });
                }
                Require(game.Session.Phase == FishingPhase.Results && game.Session.SpareBaits == 0, "Auto assist still ends trip at final exhaustion");
                return "PASS: U/Esc tree, F toggle, mouse tracking/catch, Space replacement, R settlement, manual/auto bait, exact spare use, final exhaustion and saved preference. Original save restored.";
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                focus.Invoke(game, new object[]
                {
                    Application.isFocused
                });
                JsonUtility.FromJsonOverwrite(original, game.Progress);
                game.Progress.AutoReplaceBait = previousAutoBait;
                if (!hadAutoBait)
                {
                    FishingProgress.Settings.Remove(FishingProgress.AutoBaitSetting);
                }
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
            }
        }

        private static void Handle(FishingGame game, MethodInfo method)
        {
            if (game.Town != null && game.Town.IsVisible)
            {
                game.Town.Tick(0.02f);
            }
            else
            {
                method.Invoke(game, null);
            }
        }

        private static void Require(bool value, string message)
        {
            if (!value)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}

