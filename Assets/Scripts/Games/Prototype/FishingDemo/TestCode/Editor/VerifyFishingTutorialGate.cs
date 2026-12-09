using global::System;
using global::System.Collections.Generic;
using global::System.Reflection;
using global::System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class VerifyFishingTutorialGate
    {
        private static readonly MethodInfo Tick = typeof(FishingGame).GetMethod("TickFishing", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo Shortcuts = typeof(FishingGame).GetMethod("HandleInput", BindingFlags.Instance | BindingFlags.NonPublic);

        [MenuItem("Tools/Peter28/Fishing/验证首次出海教程（Play）")]
        private static async void RunFromMenu()
        {
            Debug.Log(await Run());
        }

        [MenuItem("Tools/Peter28/Fishing/验证首次出海教程（Play）", true)]
        private static bool CanRunFromMenu()
        {
            if (!EditorApplication.isPlaying)
            {
                return false;
            }
            FishingGame game = UnityEngine.Object.FindFirstObjectByType<FishingGame>();
            return game != null && game.Town != null && game.Town.IsVisible;
        }
        private static string lastHit;

        public static async Task<string> Run()
        {
            FishingGame game = UnityEngine.Object.FindFirstObjectByType<FishingGame>();
            Require(EditorApplication.isPlaying && game != null && game.Tutorial != null && game.Town.IsVisible, "Start in FishingDemo town in Play Mode.");
            FishingTutorial tutorial = game.Tutorial;
            string save = PlayerPrefs.GetString(FishingProgress.SaveKey);
            bool hadSave = PlayerPrefs.HasKey(FishingProgress.SaveKey);
            bool hadAutoBait = FishingProgress.Settings.Contains(FishingProgress.AutoBaitSetting);
            bool previousAutoBait = game.Progress.AutoReplaceBait;
            int preference = PlayerPrefs.GetInt(FishingTutorial.PreferenceKey);
            bool hadPreference = PlayerPrefs.HasKey(FishingTutorial.PreferenceKey);
            bool wasGuided = tutorial.Guide.IsActive;
            string before = JsonUtility.ToJson(game.Progress);
            bool enabled = game.enabled;
            bool background = Application.runInBackground;
            InputSettings.BackgroundBehavior inputBackground = InputSystem.settings.backgroundBehavior;
            Vector3 townPosition = game.Town.Player.localPosition;
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                game.enabled = false;
                Application.runInBackground = true;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                game.SendMessage("OnApplicationFocus", true);
                game.Progress.Levels[2] = 3;
                game.Progress.AutoReplaceBait = true;
                PlayerPrefs.DeleteKey(FishingTutorial.PreferenceKey);
                tutorial.Guide.Cancel();
                tutorial.Guide.BeginIfNew();
                Require(!Click(Center(game.Town.Hud.WorkshopButton), game.Town.Hud.WorkshopButton), "Mask intercepts workshop on the activation frame. " + lastHit);
                await NextFrame();
                await NextFrame();
                Require(tutorial.Guide.StepIndex == 0, "First launch opens dock lesson.");
                Require(game.Town.Hud.Prompt.text.Contains("码头标签"), "Town prompt points to the permitted input.");
                Canvas.ForceUpdateCanvases();
                Vector2 dock = Center(game.Town.Hud.DockButton);
                Vector2 workshop = Center(game.Town.Hud.WorkshopButton);
                Require(tutorial.Guide.AllowsPointer(FishingTutorial.Sail, dock) && !tutorial.Guide.AllowsPointer(FishingTutorial.Sail, workshop), "Dock target follows town HUD.");
                Require(!Click(workshop, game.Town.Hud.WorkshopButton), "Mask intercepts workshop pointer. " + lastHit);
                game.Town.Hud.WorkshopButton.onClick.Invoke();
                game.Town.Hud.SoundButton.onClick.Invoke();
                game.UpgradeScreen.Open(game);
                Keys(keyboard, Key.D, Key.U, Key.Space);
                Pointer(mouse, workshop, true);
                game.Town.Tick(1f);
                Require(game.Town.Player.localPosition == townPosition && !game.UpgradeScreen.IsOpen && !game.BuyUpgradeNode("fish_school"), "World movement, shortcuts and shop are locked.");
                Keys(keyboard);
                Pointer(mouse, dock, false);
                await NextFrame();
                Require(Click(dock, game.Town.Hud.DockButton), "Pressing the dock marker reaches its real Button. " + lastHit);
                game.Town.Tick(10f);
                Require(game.Session.Phase == FishingPhase.Casting && tutorial.Guide.StepIndex == 1, "Dock walk starts a real cast.");
                game.Session.LandHook();
                tutorial.PositionPracticeFish();
                await Task.Delay(120);
                await NextFrame();
                game.Hud.Refresh();
                Canvas.ForceUpdateCanvases();
                Require(game.Hud.PromptLabel.text.Contains("金框"), "Water prompt matches the allowed lure area.");
                Vector2 water = tutorial.FishingArea().center;
                Vector2 outside = Center(game.Hud.BaitButton);
                Require(tutorial.Guide.AllowsPointer(FishingTutorial.Lure, water) && !tutorial.Guide.AllowsPointer(FishingTutorial.Lure, outside), "Lure aperture excludes the HUD.");
                Keys(keyboard, Key.F, Key.B, Key.R, Key.Space);
                Shortcuts.Invoke(game, null);
                game.Hud.ReelButton.onClick.Invoke();
                game.Hud.BaitButton.onClick.Invoke();
                game.Hud.ContinuousButton.onClick.Invoke();
                Require(game.Session.Phase == FishingPhase.Fishing && !game.ContinuousLure && game.Progress.AutoReplaceBait, "Water buttons and keyboard cannot bypass the lure step.");
                float energy = game.Session.Energy;
                Pointer(mouse, outside, true);
                FishFrame(game, 1f);
                Pointer(mouse, water, true);
                FishFrame(game, 1f);
                Require(!game.IsLuring && game.Session.FishCount == 0 && game.Session.Energy == energy, "Dragging in cannot lure, helpers and passive drain wait.");
                Pointer(mouse, water, false);
                FishFrame(game, 0.02f);
                await NextFrame();
                Pointer(mouse, water, true);
                for (int i = 0; i < 400 && tutorial.Guide.StepIndex == 1; i++)
                {
                    FishFrame(game, 1f / 60f);
                }
                Require(tutorial.Guide.StepIndex == 2 && game.Session.FishCount == 1 && game.Session.HelperFishCount == 0, "A real press and hold lands the player's fish.");
                Pointer(mouse, water, false);
                Keys(keyboard);
                await NextFrame();
                await NextFrame();
                Canvas.ForceUpdateCanvases();
                int coins = game.Progress.Coins;
                int value = game.Session.HaulValue;
                Require(Click(Center(game.Hud.ReelButton), game.Hud.ReelButton), "Highlight passes the reel click through. " + lastHit);
                Require(game.Town.IsVisible && !tutorial.Guide.IsActive && tutorial.Guide.IsDismissed && game.Progress.Coins == coins + value, "Settlement returns to town, pays once and remembers completion.");
                tutorial.Guide.BeginIfNew();
                Require(!tutorial.Guide.IsActive, "Completion suppresses automatic restart.");
                await NextFrame();
                tutorial.Replay();
                await NextFrame();
                FishingTutorialHud hud = game.GetComponentInChildren<FishingTutorialHud>();
                Require(Click(Center(hud.SkipButton), hud.SkipButton), "Skip button is a persistent hole. " + lastHit);
                await NextFrame();
                Require(!tutorial.Guide.IsActive && game.CanAct(FishingTutorial.Free), "Skipping restores normal actions.");
                Require(game.Town.Hud.Prompt.text.Contains("[E]"), "Town shortcuts return after the lesson.");
                return "PASS: first visit, dock vs workshop raycast, ground and hotkey lock, gated HUD, outside-to-inside hold, real catch, helper isolation, reel sale, completion, replay and skip.";
            }
            finally
            {
                tutorial.Guide.Cancel();
                if (!game.Town.IsVisible)
                {
                    game.ReelIn();
                }
                game.Session.ReturnToHarbor();
                game.Town.StopWalking();
                game.Town.Player.localPosition = townPosition;
                game.Town.Hud.Refresh();
                JsonUtility.FromJsonOverwrite(before, game.Progress);
                game.Progress.AutoReplaceBait = previousAutoBait;
                if (!hadAutoBait)
                {
                    FishingProgress.Settings.Remove(FishingProgress.AutoBaitSetting);
                }
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(game.Progress.UpgradeState), game.Session.Upgrades.State);
                game.Progress.UpgradeState = game.Session.Upgrades.State;
                if (hadSave)
                {
                    PlayerPrefs.SetString(FishingProgress.SaveKey, save);
                }
                else
                {
                    PlayerPrefs.DeleteKey(FishingProgress.SaveKey);
                }
                if (hadPreference)
                {
                    PlayerPrefs.SetInt(FishingTutorial.PreferenceKey, preference);
                }
                else
                {
                    PlayerPrefs.DeleteKey(FishingTutorial.PreferenceKey);
                }
                PlayerPrefs.Save();
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = inputBackground;
                Application.runInBackground = background;
                game.enabled = enabled;
                if (wasGuided)
                {
                    tutorial.Guide.Begin();
                }
            }
        }

        private static void FishFrame(FishingGame game, float seconds)
        {
            if (game.Tutorial.PracticeFish != null)
            {
                game.Tutorial.PracticeFish.Swim(seconds);
                game.Tutorial.PositionPracticeFish();
            }
            Tick.Invoke(game, new object[]
            {
                seconds
            });
        }

        private static Vector2 Center(Button button)
        {
            Canvas canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransform rect = (RectTransform)button.transform;
            return RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        }

        private static bool Click(Vector2 screen, Button expected)
        {
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = screen,
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            lastHit = "Screen " + screen + ", first hit " + (hits.Count == 0 ? "(none)" : hits[0].gameObject.name + " at order " + hits[0].sortingOrder);
            if (hits.Count == 0)
            {
                return false;
            }
            GameObject hit = hits[0].gameObject;
            GameObject pressed = ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerDownHandler);
            GameObject clicked = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit);
            if (pressed != null)
            {
                ExecuteEvents.Execute(pressed, pointer, ExecuteEvents.pointerUpHandler);
            }
            if (clicked != null && clicked == pressed)
            {
                ExecuteEvents.Execute(clicked, pointer, ExecuteEvents.pointerClickHandler);
            }
            return clicked == expected.gameObject && clicked == pressed;
        }

        private static void Keys(Keyboard keyboard, params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            InputSystem.Update();
        }

        private static void Pointer(Mouse mouse, Vector2 position, bool held)
        {
            var state = new MouseState
            {
                position = position
            };
            InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, held));
            InputSystem.Update();
        }

        private static async Task NextFrame()
        {
            int start = Time.frameCount;
            while (Time.frameCount == start)
            {
                await Task.Yield();
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
