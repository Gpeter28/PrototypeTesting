using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class WeaponController : MonoBehaviour
    {
        private const float AimDeadzone = .25f;
        private DemoGame game;
        private Transform gun;
        private CitadelDefenderMotion motion;
        private float cooldown;
        private bool mouseAimHeld;
        private bool stickAimArmed;
        private bool wasPlaying;

        public int ManualVolleyCount { get; private set; }

        public void Initialize(DemoGame owner, Transform pivot, CitadelDefenderMotion actorMotion = null)
        {
            game = owner;
            gun = pivot;
            motion = actorMotion;
        }

        private void Update()
        {
            if (!game || !game.Running)
            {
                mouseAimHeld = false;
                stickAimArmed = false;
                wasPlaying = false;
                return;
            }

            cooldown -= Time.deltaTime;
            bool manuallyAimed = TryReadManualDirection(out Vector2 direction);
            wasPlaying = true;
            if (!manuallyAimed)
            {
                var target = game.FindTarget(transform.position, game.Weapon.Range);
                if (!target)
                {
                    return;
                }

                direction = (target.Position - (Vector2)transform.position).normalized;
            }

            gun.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            motion?.Aim(direction, cooldown, game.Weapon.Interval);
            if (cooldown > 0)
            {
                return;
            }

            cooldown = game.Weapon.Interval;
            Vector2 muzzle = (Vector2)transform.position + direction * .65f;
            var context = game.Weapon.Snapshot(transform);
            bool fired = false;
            for (int i = 0; i < game.Weapon.ShotCount; i++)
            {
                var shotDirection = ShotPattern.Rotate(direction, ShotPattern.Angle(i, game.Weapon.ShotCount, game.Weapon.Spread));
                var projectile = game.ProjectileSpawner.Spawn(new SpawnRequest(muzzle, shotDirection, context));
                if (projectile)
                {
                    fired = true;
                }
            }

            if (fired)
            {
                motion?.Strike();
                game.Feedback?.Loose(muzzle, direction);
                if (manuallyAimed)
                {
                    ManualVolleyCount++;
                }
            }

            game.Sound(740, .035f, .025f);
        }

        private bool TryReadManualDirection(out Vector2 direction)
        {
            direction = Vector2.zero;
            if (!game.battlefield || !game.AllowsInput(CitadelTutorial.Aim))
            {
                mouseAimHeld = false;
                stickAimArmed = false;
                return false;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                bool onField = TryAimAtPointer(mouse, out direction);
                if (mouse.rightButton.wasPressedThisFrame)
                {
                    mouseAimHeld = wasPlaying && onField;
                }
                if (mouseAimHeld && onField)
                {
                    return true;
                }
            }
            else
            {
                mouseAimHeld = false;
            }

            var pad = Gamepad.current;
            Vector2 stick = pad != null ? pad.rightStick.ReadValue() : Vector2.zero;
            if (stick.sqrMagnitude < AimDeadzone * AimDeadzone)
            {
                stickAimArmed = true;
                return false;
            }

            direction = stick.normalized;
            return stickAimArmed;
        }

        private bool TryAimAtPointer(Mouse mouse, out Vector2 direction)
        {
            direction = Vector2.zero;
            Camera camera = game.arenaCamera;
            Vector2 screen = mouse.position.ReadValue();
            if (!camera || !camera.pixelRect.Contains(screen)
                || (game.hud.Guide && !game.hud.Guide.AllowsPointer(CitadelTutorial.Aim, screen, mouse.rightButton))
                || (EventSystem.current && EventSystem.current.IsPointerOverGameObject(mouse.deviceId)))
            {
                return false;
            }

            Vector2 world = camera.ScreenToWorldPoint(screen);
            if (!game.battlefield.playerBounds.Contains(world))
            {
                return false;
            }

            Vector2 delta = world - (Vector2)transform.position;
            direction = delta.normalized;
            return delta.sqrMagnitude > .0001f;
        }
    }
}
