using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class VerifyStonewatchTutorialGate
    {
        private const string Preference = "SwarmDemo.CitadelTutorial.Dismissed.v1";

        [MenuItem("Tools/Swarm Demo/Verify Tutorial Input")]
        private static async void RunFromMenu()
        {
            Debug.Log(await Main());
        }

        [MenuItem("Tools/Swarm Demo/Verify Tutorial Input", true)]
        private static bool CanRunFromMenu()
        {
            if (!EditorApplication.isPlaying)
            {
                return false;
            }
            var game = UnityEngine.Object.FindAnyObjectByType<DemoGame>();
            return game && game.battlefield && game.Phase == RunPhase.Ready;
        }

        private static void Require(bool condition, string reason)
        {
            if (!condition)
            {
                throw new InvalidOperationException(reason);
            }
        }

        private static async Task Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                await Awaitable.NextFrameAsync();
            }
        }

        private static async Task Until(Func<bool> condition, string reason)
        {
            for (int frame = 0; frame < 180; frame++)
            {
                if (condition())
                {
                    return;
                }
                await Awaitable.NextFrameAsync();
            }
            throw new InvalidOperationException(reason);
        }

        private static Vector2 Center(Button button)
        {
            var rect = (RectTransform)button.transform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        private static GameObject FirstHit(Vector2 point)
        {
            var hits = new List<RaycastResult>();
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = point
            };
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        private static async Task MouseAt(Mouse mouse, Vector2 point, MouseButton? button = null)
        {
            var state = new MouseState
            {
                position = point
            };
            if (button.HasValue)
            {
                state = state.WithButton(button.Value);
            }
            InputSystem.QueueStateEvent(mouse, state);
            await Frames(3);
        }

        private static async Task Click(Mouse mouse, Vector2 point)
        {
            await MouseAt(mouse, point);
            await MouseAt(mouse, point, MouseButton.Left);
            await MouseAt(mouse, point);
        }

        public static async Task<string> Main()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<DemoGame>();
            Require(EditorApplication.isPlaying && game && game.Phase == RunPhase.Ready && game.battlefield,
                "Open FissionDemo and enter Play in a fresh Ready state.");
            int preference = PlayerPrefs.GetInt(Preference, -1);
            int capture = Time.captureFramerate;
            bool initialMute = game.Muted;
            bool background = Application.runInBackground;
            var mouse = InputSystem.AddDevice<Mouse>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                Application.runInBackground = true;
                EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
                Time.captureFramerate = 30;
                PlayerPrefs.DeleteKey(Preference);
                game.Player.TestInvulnerable = true;
                game.StartRun();
                await Frames(5);
                var guide = game.hud.Guide;
                Require(guide.IsActive && guide.StepIndex == 0, "First run did not start the walk lesson.");
                var gate = UnityEngine.Object.FindAnyObjectByType<CityGate>();
                Vector2 gatePoint = game.arenaCamera.WorldToScreenPoint(gate.GetComponentInChildren<BoxCollider2D>().bounds.center);
                var buttons = game.hud.GetComponentsInChildren<Button>();
                var recruit = buttons.Single(b => b.name == "Recruit support");
                var toggle = buttons.Single(b => b.name == "Toggle tutorial");
                var cameraRect = game.arenaCamera.pixelRect;
                var field = new Vector2(cameraRect.xMin + cameraRect.width * .7f, cameraRect.center.y);
                var outside = new Vector2(cameraRect.xMin + cameraRect.width * .22f, cameraRect.center.y);
                Require(FirstHit(Center(recruit)) != recruit.gameObject && FirstHit(Center(toggle)) == toggle.gameObject,
                    "Recruit is reachable or Skip is covered by the overlay.");
                await Click(mouse, gatePoint);
                await Click(mouse, Center(recruit));
                ExecuteEvents.Execute(recruit.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape, Key.T, Key.F1, Key.F2, Key.M, Key.LeftShift));
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.Start).WithButton(GamepadButton.Select));
                await Frames(3);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(pad, new GamepadState());
                await MouseAt(mouse, field, MouseButton.Right);
                await Frames(20);
                Require(game.Running && game.Player.DashCount == 0 && !game.DemoComboUsed && game.Muted == initialMute
                    && game.Player.ManualVolleyCount == 0 && guide.StepIndex == 0, "A forbidden battle input escaped the first lesson.");
                await MouseAt(mouse, field);

                game.GainExperience(game.NextLevel);
                Require(game.Running && game.Level == 1 && game.Experience >= game.NextLevel,
                    "An early level-up interrupted the walk lesson or lost experience.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                await Until(() => guide.StepIndex == 1, "Moving did not complete lesson one.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames(3);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
                await Until(() => guide.StepIndex == 2, "A real dash did not complete lesson two.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames(8);
                Require(!guide.AllowsPointer("aim", outside) && guide.AllowsPointer("aim", field), "Aim bounds incorrect.");
                Vector2 beforeAim = game.Player.Position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                await MouseAt(mouse, outside, MouseButton.Right);
                await MouseAt(mouse, field, MouseButton.Right);
                await Frames(20);
                Require(game.Player.Position == beforeAim && game.Player.ManualVolleyCount == 0 && guide.StepIndex == 2,
                    "Movement or a right-click dragged in from outside escaped the aim lesson.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await MouseAt(mouse, field);
                await MouseAt(mouse, field, MouseButton.Right);
                await Until(() => guide.StepIndex == 3, "A fresh right-click in the firing lane failed to shoot.");
                await MouseAt(mouse, field);
                var orb = UnityEngine.Object.Instantiate(game.experiencePrefab, game.Player.Position, Quaternion.identity, game.actorRoot);
                orb.Initialize(game, 1);
                await Until(() => !guide.IsActive && game.Phase == RunPhase.Upgrade, "Collecting XP did not finish and release banked upgrades.");
                Require(guide.IsDismissed && game.Level == 2, "Completion preference or level-up incorrect.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit1));
                await Until(() => game.Running, "The deferred upgrade choice is blocked.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames(3);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.H));
                await Until(() => guide.StepIndex == 0, "H did not replay the tutorial.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames(3);
                await Click(mouse, Center(toggle));
                Require(!guide.IsActive && guide.IsDismissed && game.Running, "Clicking Skip failed or caused an unrelated action.");
                guide.BeginIfNew();
                Require(!guide.IsActive, "A dismissed tutorial restarted automatically.");
                await Click(mouse, gatePoint);
                Require(game.Phase == RunPhase.EnteringTown || game.Phase == RunPhase.Town, "Gate was still blocked after dismissal.");
                return "PASS: first-run walk, real dash, aim from inside, forbidden aim drag, XP pickup, deferred three-choice upgrade, gate/recruit/submit/shortcut blocks, H replay, Skip button and restored gate.";
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                if (preference == -1)
                {
                    PlayerPrefs.DeleteKey(Preference);
                }
                else
                {
                    PlayerPrefs.SetInt(Preference, preference);
                }
                PlayerPrefs.Save();
                Time.captureFramerate = capture;
                Application.runInBackground = background;
                game.Restart();
            }
        }
    }
}
