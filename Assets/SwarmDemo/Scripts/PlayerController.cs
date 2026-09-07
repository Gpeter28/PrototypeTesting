using UnityEngine;
using UnityEngine.InputSystem;

namespace SwarmDemo
{
    public sealed class PlayerController : MonoBehaviour
    {
        DemoGame game;
        SpriteRenderer body;
        Transform gun;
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
            DemoVisuals.Sprite("Shadow", transform, game.disc, new Vector2(.08f, -.12f), Vector2.one * .85f, new Color(0, 0, 0, .6f), 1);
            DemoVisuals.Sprite("Shield ring", transform, game.ring, Vector2.zero, Vector2.one * 1.1f, new Color(.15f, .55f, .52f), 2);
            body = DemoVisuals.Sprite("Pilot", transform, game.disc, Vector2.zero, Vector2.one * .68f, DemoVisuals.Cyan, 4);
            DemoVisuals.Sprite("Core", transform, game.diamond, Vector2.zero, Vector2.one * .30f, new Color(.02f, .18f, .22f), 5);
            gun = new GameObject("Weapon pivot").transform;
            gun.SetParent(transform, false);
            DemoVisuals.Sprite("Barrel", gun, game.square, new Vector2(.44f, 0), new Vector2(.65f, .19f), new Color(.8f, 1, .96f), 3);
            gameObject.AddComponent<WeaponController>().Initialize(game, gun);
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

            Vector2 p = Position + Vector2.ClampMagnitude(move, 1) * (6 + game.Weapon.Mobility * .8f) * Time.deltaTime;
            transform.position = new Vector2(Mathf.Clamp(p.x, -29, 29), Mathf.Clamp(p.y, -29, 29));
            invulnerable -= Time.deltaTime;
            body.color = invulnerable > 0 && Mathf.Sin(Time.time * 45) > 0 ? Color.white : DemoVisuals.Cyan;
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
