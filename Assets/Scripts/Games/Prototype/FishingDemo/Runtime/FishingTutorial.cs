using Peter28.System.TutorialSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingTutorial : MonoBehaviour
    {
        public const string PreferenceKey = "Peter28.FishingDemo.FirstTrip.v1";
        public const string Sail = "sail";
        public const string Lure = "lure";
        public const string Reel = "reel";
        public const string Free = "free";
        private const string Skip = "skip";
        private FishingGame game;
        private FishingTutorialHud hud;
        private bool acceptedHold;
        private bool ignoreUntilRelease;
        private UnityEngine.EventSystems.EventSystem navigationOwner;
        private bool previousNavigation;

        public TutorialGuide Guide { get; private set; }
        public FishingFishView PracticeFish { get; private set; }

        public void Initialize(FishingGame owner)
        {
            game = owner;
            hud = new GameObject("First trip instructions", typeof(RectTransform)).AddComponent<FishingTutorialHud>();
            hud.transform.SetParent(transform, false);
            hud.Initialize(game, SkipGuide, Replay);
            Guide = gameObject.AddComponent<TutorialGuide>();
            TutorialTarget dock = TutorialTarget.ForRect(Sail, DockButton);
            TutorialTarget fish = new TutorialTarget(Lure, FishingArea);
            TutorialTarget reel = TutorialTarget.ForRect(Reel, () => (RectTransform)game.Hud.ReelButton.transform);
            Guide.Configure(PreferenceKey, new TutorialStep(Sail, dock), new TutorialStep(Lure, fish), new TutorialStep(Reel, reel));
            Guide.SetPersistentTargets(TutorialTarget.ForRect(Skip, () => (RectTransform)hud.SkipButton.transform, false));
            if (game.UpgradeScreen != null)
            {
                Guide.GuardPanel(game.UpgradeScreen.GetComponent<UIDocument>().rootVisualElement);
            }
            Guide.Changed += OnStepChanged;
            Guide.BeginIfNew();
            Refresh();
        }

        public void Replay()
        {
            if (!Guide.IsActive && InHarbor())
            {
                if (game.Town != null)
                {
                    game.Town.StopWalking();
                }
                Guide.Begin();
            }
        }

        private void SkipGuide()
        {
            if (Guide.IsActive && Guide.AllowsAction(Skip))
            {
                Guide.Skip();
            }
        }

        public void OnCast(FishingFishView firstFish)
        {
            if (Guide.IsActive && Guide.AllowsAction(Sail))
            {
                PracticeFish = firstFish;
                Guide.Advance();
            }
        }

        public void PositionPracticeFish()
        {
            if (PracticeFish != null && PracticeFish.Available)
            {
                // Keep the first fish in the open water between the two HUD columns.
                Vector2 center = game.World.WorldCamera.ViewportToScreenPoint(new Vector3(0.5f, 0.45f, 0f));
                PracticeFish.transform.position = game.World.ScreenToWater(center);
            }
        }

        public Rect FishingArea()
        {
            if (PracticeFish == null || !PracticeFish.Available || game.Session.Phase != FishingPhase.Fishing)
            {
                return Rect.zero;
            }
            Camera camera = game.World.WorldCamera;
            Vector2 center = camera.WorldToScreenPoint(PracticeFish.transform.position);
            float pixelsPerUnit = camera.pixelHeight / (2f * camera.orthographicSize);
            float halfSize = Mathf.Min(game.Session.CatchRadius * 0.68f, 1.45f) * pixelsPerUnit;
            return new Rect(center.x - halfSize, center.y - halfSize, halfSize * 2f, halfSize * 2f);
        }

        public bool ReadLure(Vector2 pointer, bool pressed, bool held)
        {
            if (!held)
            {
                ignoreUntilRelease = false;
                acceptedHold = false;
            }
            if (ignoreUntilRelease)
            {
                return false;
            }
            if (!Guide.IsActive)
            {
                return held || game.ContinuousLure;
            }
            if (!Guide.AllowsPointer(Lure, pointer))
            {
                acceptedHold = false;
                return false;
            }
            if (pressed)
            {
                acceptedHold = true;
            }
            return held && acceptedHold;
        }

        public void ResetHold()
        {
            acceptedHold = false;
            ignoreUntilRelease = UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;
        }

        public void OnPlayerCatch()
        {
            if (Guide.IsActive && Guide.AllowsAction(Lure))
            {
                PracticeFish = null;
                Guide.Advance();
            }
        }

        public void OnReturn()
        {
            if (Guide.IsActive && Guide.AllowsAction(Reel))
            {
                Guide.Advance();
            }
        }

        public void Refresh()
        {
            hud.SetState(Guide.StepIndex, InHarbor(), game.Town != null, game.Session.Phase == FishingPhase.Casting);
        }

        private void OnStepChanged()
        {
            ResetHold();
            if (Guide.IsActive && navigationOwner == null)
            {
                navigationOwner = UnityEngine.EventSystems.EventSystem.current;
                if (navigationOwner != null)
                {
                    previousNavigation = navigationOwner.sendNavigationEvents;
                    navigationOwner.sendNavigationEvents = false;
                }
            }
            if (!Guide.IsActive)
            {
                PracticeFish = null;
                RestoreNavigation();
            }
            if (game.Town != null && game.Town.IsVisible)
            {
                game.Town.Hud.Refresh();
            }
            Refresh();
        }

        private void RestoreNavigation()
        {
            if (navigationOwner != null)
            {
                navigationOwner.sendNavigationEvents = previousNavigation;
                navigationOwner = null;
            }
        }

        private RectTransform DockButton()
        {
            return game.Town != null ? (RectTransform)game.Town.Hud.DockButton.transform : (RectTransform)game.Hud.StartButton.transform;
        }

        private bool InHarbor()
        {
            return (game.Town == null || game.Town.IsVisible) && (game.UpgradeScreen == null || !game.UpgradeScreen.IsOpen) && (game.Session.Phase == FishingPhase.Harbor || game.Session.Phase == FishingPhase.Results);
        }

        private void OnDestroy()
        {
            RestoreNavigation();
            if (Guide != null)
            {
                Guide.Changed -= OnStepChanged;
            }
        }
    }
}
