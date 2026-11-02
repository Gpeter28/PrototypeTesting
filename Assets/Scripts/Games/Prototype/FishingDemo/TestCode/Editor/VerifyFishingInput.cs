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
            string original = JsonUtility.ToJson(game.Progress);
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            MethodInfo handle = typeof(FishingGame).GetMethod("HandleInput", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo tick = typeof(FishingGame).GetMethod("TickFishing", BindingFlags.Instance | BindingFlags.NonPublic);
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.U));
                InputSystem.Update();
                handle.Invoke(game, null);
                Require(game.UpgradeScreen.IsOpen, "U opens the upgrade tree");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                InputSystem.Update();
                handle.Invoke(game, null);
                Require(game.Session.Phase == FishingPhase.Harbor, "Tree consumes fishing shortcuts");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                InputSystem.Update();
                handle.Invoke(game, null);
                Require(!game.UpgradeScreen.IsOpen, "Escape closes tree without casting");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                InputSystem.Update();
                handle.Invoke(game, null);
                Require(game.Session.Phase == FishingPhase.Casting, "Space starts casting");
                game.Session.LandHook();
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
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                InputSystem.Update();
                handle.Invoke(game, null);
                Require(game.Session.SpareBaits == 1, "Space replaces bait");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                InputSystem.Update();
                handle.Invoke(game, null);
                Require(game.Session.Phase == FishingPhase.Results, "R reels in");
                return "PASS: U opens tree, Space blocked in tree, Escape closes tree, mouse hook movement, held catch, Space cast/replace and R settlement. Input devices removed and save restored.";
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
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

