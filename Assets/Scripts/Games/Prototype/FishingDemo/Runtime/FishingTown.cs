using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingTown : MonoBehaviour
    {
        public Camera TownCamera;
        public GameObject Scenery;
        public Transform Player;
        public SpriteRenderer PlayerBody;
        public Sprite[] WalkFrames;
        public FishingTownHud Hud;
        public float WalkSpeed = 6.2f;
        public float WorkshopX = -7.45f;
        public float DockX = 11.1f;
        public float GroundY = -4.15f;
        public float InteractionDistance = 1.35f;
        public Vector2 WalkLimits = new Vector2(-14.4f, 14.4f);
        private FishingGame game;
        private float destination;
        private float animationTime;
        private bool walkingToPoint;
        private int arrivalAction;

        public bool IsVisible { get; private set; }

        public bool AtWorkshop
        {
            get
            {
                return Mathf.Abs(Player.localPosition.x - WorkshopX) <= InteractionDistance;
            }
        }

        public bool AtDock
        {
            get
            {
                return Mathf.Abs(Player.localPosition.x - DockX) <= InteractionDistance;
            }
        }

        public bool CanUpgrade
        {
            get
            {
                return IsVisible && AtWorkshop;
            }
        }

        public void Initialize(FishingGame owner)
        {
            game = owner;
            Hud.Initialize(this, owner);
            Enter(false);
        }

        public void Enter(bool showReceipt)
        {
            StopWalking();
            IsVisible = true;
            if (showReceipt)
            {
                Player.localPosition = new Vector3(DockX - 0.8f, GroundY, 0f);
                PlayerBody.flipX = true;
            }
            TownCamera.orthographicSize = Mathf.Max(9f, 16f / Mathf.Max(0.1f, TownCamera.aspect));
            Scenery.SetActive(true);
            TownCamera.enabled = true;
            game.World.WorldCamera.enabled = false;
            SetInterfaceVisible(true);
            if (showReceipt)
            {
                Hud.ShowReceipt();
            }
            Hud.Refresh();
        }

        public void Leave()
        {
            StopWalking();
            IsVisible = false;
            Scenery.SetActive(false);
            TownCamera.enabled = false;
            game.World.WorldCamera.enabled = true;
            game.Hud.Layouts.Replace(FishingHud.FishingPage);
        }

        public void SetInterfaceVisible(bool visible)
        {
            if (IsVisible && visible)
            {
                game.Hud.Layouts.Replace(FishingHud.TownPage);
            }
            else
            {
                game.Hud.Layouts.Hide(FishingHud.TownPage);
            }
        }

        public void VisitWorkshop()
        {
            WalkTo(WorkshopX, 1);
        }

        public void VisitDock()
        {
            WalkTo(DockX, 2);
        }

        public void WalkTo(float x, int action = 0)
        {
            bool allowed = action == 2 && Mathf.Approximately(x, DockX) ? game.CanAct(FishingTutorial.Sail) : game.CanAct(FishingTutorial.Free);
            if (!allowed || !IsVisible || game.UpgradeScreen.IsOpen)
            {
                return;
            }
            destination = Mathf.Clamp(x, WalkLimits.x, WalkLimits.y);
            arrivalAction = action;
            walkingToPoint = true;
        }

        public void StopWalking()
        {
            walkingToPoint = false;
            arrivalAction = 0;
        }

        public void Interact()
        {
            if (!game.CanAct(FishingTutorial.Free) || !IsVisible || game.UpgradeScreen.IsOpen)
            {
                return;
            }
            StopWalking();
            if (AtWorkshop)
            {
                game.UpgradeScreen.Open(game);
            }
            else if (AtDock)
            {
                game.StartTrip();
            }
        }

        public void Tick(float deltaTime)
        {
            Keyboard keyboard = Keyboard.current;
            if (game.UpgradeScreen.IsOpen)
            {
                if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.uKey.wasPressedThisFrame))
                {
                    game.UpgradeScreen.Close();
                }
                return;
            }
            TownCamera.orthographicSize = Mathf.Max(9f, 16f / Mathf.Max(0.1f, TownCamera.aspect));
            float axis = 0f;
            bool free = game.CanAct(FishingTutorial.Free);
            if (keyboard != null && free)
            {
                axis = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                if (keyboard.uKey.wasPressedThisFrame)
                {
                    VisitWorkshop();
                }
                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    VisitDock();
                }
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    Interact();
                }
                if (keyboard.mKey.wasPressedThisFrame)
                {
                    game.Sound.ToggleMute();
                }
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    StopWalking();
                }
            }
            if (!IsVisible || game.UpgradeScreen.IsOpen)
            {
                return;
            }
            Mouse mouse = Mouse.current;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (free && mouse != null && mouse.leftButton.wasPressedThisFrame && !overUi)
            {
                Vector2 screen = mouse.position.ReadValue();
                if (screen.x >= 0f && screen.x <= Screen.width && screen.y >= 0f && screen.y <= Screen.height)
                {
                    Vector3 world = TownCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
                    WalkTo(Scenery.transform.InverseTransformPoint(world).x);
                }
            }
            float step = Mathf.Max(0f, deltaTime) * WalkSpeed;
            float previousX = Player.localPosition.x;
            float x = previousX;
            if (Mathf.Abs(axis) > 0.1f)
            {
                StopWalking();
                x += axis * step;
            }
            else if (walkingToPoint)
            {
                x = Mathf.MoveTowards(x, destination, step);
            }
            x = Mathf.Clamp(x, WalkLimits.x, WalkLimits.y);
            bool moving = Mathf.Abs(x - previousX) > 0.0001f;
            Player.localPosition = new Vector3(x, GroundY, 0f);
            if (moving)
            {
                PlayerBody.flipX = x < previousX;
                animationTime += deltaTime * 9f;
            }
            else
            {
                animationTime = 1f;
            }
            PlayerBody.sprite = WalkFrames[Mathf.FloorToInt(animationTime) % WalkFrames.Length];
            PlayerBody.transform.localScale = new Vector3(1f, 1f + Mathf.Sin(Time.time * 2.2f) * (moving ? 0f : 0.012f), 1f);
            if (walkingToPoint && Mathf.Abs(x - destination) < 0.02f)
            {
                int action = arrivalAction;
                StopWalking();
                if (action == 2 && AtDock)
                {
                    game.StartTrip();
                }
                else if (action != 0)
                {
                    Interact();
                }
            }
            Hud.Refresh(walkingToPoint && arrivalAction == 2);
        }
    }
}
