using Peter28.System.SkillSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Peter28.System.OrbitRogue
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class OrbitPlayer : MonoBehaviour
    {
        public OrbitCamera CameraRig;
        public OrbitActorView View;
        public OrbitGame Game;
        public float MoveSpeed = 6f;
        private const int BaseDamage = 25;
        public int Damage = BaseDamage;
        public SkillDefinition MeleeSkill;
        private SkillCaster skillCaster;
        public int Health { get; private set; } = 100;
        public int MaxHealth { get; private set; } = 100;
        public float DashRemaining
        {
            get
            {
                return Mathf.Max(0f, nextDash - Time.time);
            }
        }
        private CharacterController controller;
        private Vector3 facing = Vector3.forward;
        private Vector3 dashDirection;
        private float dashUntil;
        private float nextDash;
        private float nextAttack;
        private float invulnerableUntil;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (Game == null || !Game.IsRunning)
            {
                if (skillCaster != null)
                {
                    skillCaster.Cancel();
                }
                View.Speed = 0f;
                return;
            }
            if (skillCaster != null)
            {
                skillCaster.Tick(Time.deltaTime);
            }
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys == null)
            {
                return;
            }
            Vector2 input = Vector2.zero;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed)
            {
                input.y += 1f;
            }
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed)
            {
                input.y -= 1f;
            }
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed)
            {
                input.x += 1f;
            }
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed)
            {
                input.x -= 1f;
            }
            Vector3 movement = CameraRig.Right * input.x + CameraRig.Forward * input.y;
            movement = Vector3.ClampMagnitude(movement, 1f);
            if (movement.sqrMagnitude > 0.01f)
            {
                facing = movement.normalized;
            }
            if (mouse != null && !mouse.rightButton.isPressed)
            {
                Ray ray = CameraRig.GetComponent<Camera>().ScreenPointToRay(mouse.position.ReadValue());
                Plane plane = new Plane(Vector3.up, transform.position);
                if (plane.Raycast(ray, out float distance))
                {
                    Vector3 aim = ray.GetPoint(distance) - transform.position;
                    if (aim.sqrMagnitude > 0.05f)
                    {
                        facing = aim.normalized;
                    }
                }
            }
            if ((keys.spaceKey.wasPressedThisFrame || keys.leftShiftKey.wasPressedThisFrame) && Time.time >= nextDash)
            {
                dashDirection = movement.sqrMagnitude > 0.01f ? movement.normalized : facing;
                dashUntil = Time.time + 0.18f;
                invulnerableUntil = dashUntil + 0.1f;
                nextDash = Time.time + 1.15f;
                Game.Effect(transform.position, 0.8f, new Color(0.3f, 0.95f, 1f));
            }
            bool dashing = Time.time < dashUntil;
            Vector3 velocity = dashing ? dashDirection * 22f : movement * MoveSpeed;
            controller.Move((velocity + Vector3.down * 5f) * Time.deltaTime);
            View.Facing = facing;
            View.Speed = movement.magnitude;
            if (mouse != null && mouse.leftButton.isPressed && !mouse.rightButton.isPressed && Time.time >= nextAttack)
            {
                nextAttack = Time.time + 0.33f;
                Strike(facing);
            }
        }

        public void Strike(Vector3 direction)
        {
            if (Game == null || !Game.IsRunning || direction.sqrMagnitude < 0.001f)
            {
                return;
            }
            if (MeleeSkill == null)
            {
                Game.Attack(transform.position, direction, Damage);
                return;
            }
            if (skillCaster == null)
            {
                skillCaster = GetComponent<SkillCaster>();
                if (skillCaster == null)
                {
                    skillCaster = gameObject.AddComponent<SkillCaster>();
                }
                skillCaster.Space = SkillSpace.ThreeD;
                skillCaster.Skill = MeleeSkill;
                skillCaster.ManualTick = true;
                skillCaster.HitFrameReached += ShowStrike;
            }
            if (!skillCaster.IsPlaying)
            {
                skillCaster.Cast(MeleeSkill, Quaternion.LookRotation(direction, Vector3.up), Damage - BaseDamage);
            }
        }

        private void ShowStrike(SkillHitFrame hit, Vector3 center)
        {
            center.y = transform.position.y;
            Game.Effect(center, hit.Radius, new Color(0.35f, 1f, 1f));
        }

        private void OnDisable()
        {
            if (skillCaster != null)
            {
                skillCaster.Cancel();
            }
        }

        public void Hit(int damage)
        {
            if (!Game.IsRunning || Time.time < invulnerableUntil)
            {
                return;
            }
            Health = Mathf.Max(0, Health - damage);
            invulnerableUntil = Time.time + 0.55f;
            View.Flash();
            if (Health == 0)
            {
                Game.Finish(false);
            }
        }

        public void Upgrade(int choice)
        {
            if (choice == 0)
            {
                Damage += 12;
            }
            else if (choice == 1)
            {
                MoveSpeed += 1.3f;
            }
            else
            {
                MaxHealth += 30;
            }
            Health = MaxHealth;
        }
    }
}
