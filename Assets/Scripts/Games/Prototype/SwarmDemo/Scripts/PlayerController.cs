using UnityEngine;
using UnityEngine.InputSystem;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class PlayerController : MonoBehaviour
    {
        DemoGame game;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Transform gun;
        [SerializeField] private WeaponController weapon;
        private Color normalColor;
        float invulnerable;
        public int Health { get; private set; } = 100;
        public bool TestInvulnerable { get; set; }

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
            weapon.Initialize(game, gun);
        }

        void Update()
        {
            if (!game || !game.Running)
            {
                return;
            }

            var keyboard = Keyboard.current;
            Vector2 move = Vector2.zero;
            if (keyboard != null)
            {
                move.x = ((keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) ? 1 : 0) - ((keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) ? 1 : 0);
                move.y = ((keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) ? 1 : 0) - ((keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) ? 1 : 0);
            }

            if (Gamepad.current != null)
            {
                move += Gamepad.current.leftStick.ReadValue();
            }

            Vector2 p = Position + Vector2.ClampMagnitude(move, 1) * (6 + game.Weapon.MovementBonus) * Time.deltaTime;
            transform.position = game.battlefield ? game.battlefield.ClampPlayer(p)
                : new Vector2(Mathf.Clamp(p.x, -29, 29), Mathf.Clamp(p.y, -29, 29));
            invulnerable -= Time.deltaTime;
            body.color = invulnerable > 0 && Mathf.Sin(Time.time * 45) > 0 ? Color.white : normalColor;
        }

        public void Damage(int damage)
        {
            if (invulnerable > 0 || !game.Running || TestInvulnerable)
            {
                return;
            }

            Health = Mathf.Max(0, Health - damage);
            invulnerable = .65f;
            game.Pulse(Position, DemoVisuals.Orange, 1.3f);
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
