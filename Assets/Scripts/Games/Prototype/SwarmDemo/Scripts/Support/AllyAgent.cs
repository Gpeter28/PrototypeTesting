using Peter28.System.SkillSystem;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class AllyAgent : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private SkillDefinition meleeSkill;
        private SkillCaster skillCaster;
        private DemoGame game;
        private UpgradeDefinition definition;
        private CitadelDefenderMotion motion;
        private Vector2 step;
        private Vector2 rallyPoint;
        private float cooldown;
        private float flash;
        private Color color;
        public float Health { get; private set; }
        public bool Alive { get; private set; }
        public UpgradeKind Kind { get; private set; }
        public SkillDefinition MeleeSkill
        {
            get
            {
                return meleeSkill;
            }
        }
        public Vector2 Position
        {
            get
            {
                return transform.position;
            }
        }

        public void Initialize(DemoGame owner, UpgradeDefinition data, Vector2 origin)
        {
            game = owner;
            definition = data;
            Kind = data.kind;
            rallyPoint = origin + Vector2.right * 5;
            Health = definition.unitHealth;
            Alive = true;
            color = body.color;
            if (meleeSkill != null)
            {
                skillCaster = GetComponent<SkillCaster>();
                if (skillCaster == null)
                {
                    skillCaster = gameObject.AddComponent<SkillCaster>();
                }
                skillCaster.Space = SkillSpace.TwoD;
                skillCaster.Skill = meleeSkill;
                skillCaster.ManualTick = true;
                skillCaster.HitFrameReached -= ShowMeleeStrike;
                skillCaster.HitFrameReached += ShowMeleeStrike;
            }
            if (game.battlefield)
            {
                CitadelDefender role = Kind == UpgradeKind.ArcherCamp ? CitadelDefender.HouseholdBowman :
                    Kind == UpgradeKind.GeneralCamp ? CitadelDefender.HouseholdMarshal : CitadelDefender.HouseholdGuard;
                motion = new CitadelDefenderMotion(body, weaponPivot, role);
            }
        }

        private void Update()
        {
            if (!Alive || !game.Running)
            {
                return;
            }
            if (skillCaster != null)
            {
                skillCaster.Tick(Time.deltaTime);
            }
            cooldown -= Time.deltaTime;
            flash -= Time.deltaTime;
            body.color = flash > 0 ? Color.white : color;
            var target = game.FindTarget(Position, 36);
            Vector2 goal = target ? target.Position : rallyPoint;
            Vector2 direction = goal - Position;
            Vector2 start = Position;
            float stopRange = target ? definition.supportRange : .2f;
            if (direction.magnitude > stopRange)
            {
                Vector2 separation = Vector2.zero;
                foreach (var other in game.supportDirector.Allies)
                {
                    if (other == this || !other || !other.Alive)
                    {
                        continue;
                    }
                    Vector2 delta = Position - other.Position;
                    if (delta.sqrMagnitude > .001f && delta.sqrMagnitude < .64f)
                    {
                        separation += delta.normalized * .5f;
                    }
                }
                var next = Position + Vector2.ClampMagnitude(direction.normalized + separation, 1) * definition.unitSpeed * Time.deltaTime;
                transform.position = game.battlefield.ClampPlayer(next);
            }
            step = Position - start;
            if (direction.sqrMagnitude > .001f)
            {
                weaponPivot.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            }
            if (target && direction.magnitude <= definition.supportRange + target.Radius)
            {
                motion?.Aim(direction.normalized, cooldown, definition.attackInterval);
                if (cooldown <= 0)
                {
                    cooldown = Mathf.Max(.05f, definition.attackInterval);
                    if (skillCaster != null)
                    {
                        if (!skillCaster.IsPlaying && skillCaster.Cast(meleeSkill, weaponPivot.rotation))
                        {
                            motion?.Strike();
                        }
                    }
                    else if (SupportAttack.Fire(game, definition, transform, Position + direction.normalized * .45f, target))
                    {
                        motion?.Strike();
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (Alive && game.Running)
            {
                motion?.Draw(step, false, Time.deltaTime);
            }
        }

        private void ShowMeleeStrike(SkillHitFrame hit, Vector3 center)
        {
            if (game.Feedback != null)
            {
                game.Feedback.Slash(center, skillCaster.CastRotation * Vector3.right, true);
            }
            else
            {
                game.Pulse(center, definition.accent, hit.Radius * 2f);
            }
        }

        private void OnDisable()
        {
            if (skillCaster != null)
            {
                skillCaster.Cancel();
            }
        }

        public void TakeDamage(float damage)
        {
            if (!Alive || !game.Running)
            {
                return;
            }
            Health = Mathf.Max(0, Health - Mathf.Max(0, damage));
            flash = .1f;
            if (damage > 0f)
            {
                motion?.Flinch();
                game.Feedback?.Hurt(Position, -weaponPivot.right);
            }
            if (Health <= 0)
            {
                Alive = false;
                game.supportDirector.Allies.Remove(this);
                if (game.Feedback)
                {
                    game.Feedback.Defeat(Position, -weaponPivot.right, .35f);
                }
                else
                {
                    game.Pulse(Position, color, .9f);
                }
                Destroy(gameObject);
            }
        }
    }
}
