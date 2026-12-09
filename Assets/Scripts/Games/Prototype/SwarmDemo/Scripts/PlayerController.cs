using UnityEngine;
using UnityEngine.InputSystem;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class PlayerController : MonoBehaviour
    {
        public const float DashCooldown = 3f;
        private const float DashDuration = .18f;
        private const float DashSpeed = 20f;

        private DemoGame game;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Transform gun;
        [SerializeField] private WeaponController weapon;
        private CitadelDefenderMotion motion;
        private Vector2 step;
        private Color normalColor;
        private float invulnerable;
        private float dashRemaining;
        private Vector2 lastMoveDirection = Vector2.right;
        private Vector2 dashDirection;
        private bool acceptingDashInput;

        public int Health { get; private set; } = 100;
        public bool TestInvulnerable { get; set; }
        public float DashCooldownRemaining { get; private set; }
        public int DashCount { get; private set; }
        public float DistanceMoved { get; private set; }

        public int ManualVolleyCount
        {
            get
            {
                return weapon.ManualVolleyCount;
            }
        }

        public Vector2 Position
        {
            get
            {
                return transform.position;
            }
        }

        public void Initialize(DemoGame owner)
        {
            game = owner;
            normalColor = body.color;
            if (game.battlefield)
            {
                motion = new CitadelDefenderMotion(body, gun, CitadelDefender.StoneoathKnight);
            }
            weapon.Initialize(game, gun, motion);
        }

        private void Update()
        {
            if (!game || !game.Running)
            {
                acceptingDashInput = false;
                return;
            }

            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            Vector2 move = Vector2.zero;
            bool canMove = game.AllowsInput(CitadelTutorial.Move);
            if (canMove && keyboard != null)
            {
                move.x = ((keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) ? 1 : 0) - ((keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) ? 1 : 0);
                move.y = ((keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) ? 1 : 0) - ((keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) ? 1 : 0);
            }

            if (canMove && pad != null)
            {
                move += pad.leftStick.ReadValue();
            }

            move = Vector2.ClampMagnitude(move, 1f);
            if (move.sqrMagnitude > .01f)
            {
                lastMoveDirection = move.normalized;
            }

            float delta = Time.deltaTime;
            DashCooldownRemaining = Mathf.Max(0f, DashCooldownRemaining - delta);
            bool dashPressed = (keyboard != null && (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame))
                || (pad != null && pad.rightShoulder.wasPressedThisFrame);
            if (acceptingDashInput && dashPressed)
            {
                TryDash(lastMoveDirection);
            }
            acceptingDashInput = true;

            Vector2 start = Position;
            float dashTime = Mathf.Min(dashRemaining, delta);
            if (dashTime > 0f)
            {
                Move(dashDirection * DashSpeed * dashTime);
                dashRemaining -= dashTime;
            }

            Vector2 beforeWalking = Position;
            Move(move * (6f + game.Weapon.MovementBonus) * (delta - dashTime));
            step = Position - start;
            DistanceMoved += Vector2.Distance(beforeWalking, Position);
            invulnerable -= delta;
            if (dashRemaining > 0f)
            {
                body.color = DemoVisuals.Cyan;
            }
            else
            {
                body.color = invulnerable > 0 && Mathf.Sin(Time.time * 45) > 0 ? Color.white : normalColor;
            }
        }

        private void LateUpdate()
        {
            if (game && game.Running)
            {
                motion?.Draw(step, dashRemaining > 0f, Time.deltaTime);
            }
        }

        private void Move(Vector2 offset)
        {
            Vector2 next = Position + offset;
            transform.position = game.battlefield ? game.battlefield.ClampPlayer(next)
                : new Vector2(Mathf.Clamp(next.x, -29, 29), Mathf.Clamp(next.y, -29, 29));
        }

        public bool TryDash(Vector2 direction)
        {
            if (!game || !game.Running || !game.battlefield || DashCooldownRemaining > 0f
                || !game.AllowsInput(CitadelTutorial.Dash))
            {
                return false;
            }

            dashDirection = direction.sqrMagnitude > .01f ? direction.normalized : lastMoveDirection;
            dashRemaining = DashDuration;
            DashCooldownRemaining = DashCooldown;
            DashCount++;
            if (game.Feedback)
            {
                game.Feedback.Dash(Position, dashDirection);
            }
            else
            {
                game.Pulse(Position, DemoVisuals.Cyan, 1.6f);
            }
            game.Sound(460, .11f, .09f);
            return true;
        }

        public void Damage(int damage)
        {
            if (invulnerable > 0 || dashRemaining > 0f || !game.Running || TestInvulnerable)
            {
                return;
            }

            Health = Mathf.Max(0, Health - damage);
            invulnerable = .65f;
            if (game.Feedback)
            {
                if (damage > 0)
                {
                    motion?.Flinch();
                    game.Feedback.Hurt(Position, -lastMoveDirection);
                }
            }
            else
            {
                game.Pulse(Position, DemoVisuals.Orange, 1.3f);
            }
            game.Sound(140, .13f, .15f);
            if (Health <= 0)
            {
                game.End(false);
            }
        }

        public void Heal(int amount)
        {
            Health = Mathf.Min(100, Health + amount);
        }
    }
}
