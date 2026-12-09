using Peter28.System.SkillSystem;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class EnemyAgent : MonoBehaviour, ISkillHitReceiver
    {
        DemoGame game;
        [SerializeField] private SpriteRenderer body;
        Color color;
        float health;
        float speed;
        float flash;
        int reward;
        private float allyAttackCooldown;
        private CitadelEnemyAttack specialAttack;
        private RaiderAnimation animationView;
        private Vector2 lookDirection = Vector2.left;
        private float targetRangeSquared;
        internal bool HuntsKnight { get; private set; }
        public int SpawnId { get; private set; }
        public float Radius { get; private set; }
        public bool Alive { get; private set; }
        public float Health
        {
            get
            {
                return Mathf.Max(0f, health);
            }
        }
        public CombatTeam Team
        {
            get
            {
                return CombatTeam.Enemy;
            }
        }

        public Vector2 Position
        {
            get
            {
                return transform.position;
            }
        }

        public void Initialize(DemoGame owner, int id, int kind, float difficulty)
        {
            game = owner;
            SpawnId = id;
            Alive = true;
            Radius = kind == 2 ? .63f : kind == 1 ? .30f : .43f;
            health = (kind == 2 ? 65 : kind == 1 ? 12 : 23) * difficulty;
            speed = kind == 2 ? 1.25f : kind == 1 ? 3.3f : 1.8f;
            speed += Mathf.Min(.9f, game.Elapsed / 180);
            reward = kind == 2 ? 5 : 2;
            color = body.color;
            if (game.battlefield && kind >= 0 && kind <= 2)
            {
                animationView = new RaiderAnimation(body, kind, id, Position);
            }
            if (game.battlefield && (kind == 1 || kind == 2))
            {
                specialAttack = new CitadelEnemyAttack(game, this, kind == 2);
            }
        }

        internal void AssignFlank(int wave)
        {
            HuntsKnight = true;
            health = 26 + 12 * wave;
            speed += .4f;
            reward = 4;
            color = new Color(.95f, .67f, .24f);
            body.color = color;
        }

        void Update()
        {
            if (!Alive || !game.Running)
            {
                return;
            }

            Vector2 direction = game.Player.Position - Position;
            AllyAgent ally = !HuntsKnight && game.supportDirector ? game.supportDirector.FindClosestAlly(Position, direction.magnitude) : null;
            if (ally)
            {
                direction = ally.Position - Position;
            }
            targetRangeSquared = direction.sqrMagnitude;
            if (targetRangeSquared > .001f)
            {
                lookDirection = direction.normalized;
            }
            allyAttackCooldown -= Time.deltaTime;
            flash -= Time.deltaTime;
            body.color = flash > 0 ? Color.white : color;
            if (specialAttack != null && specialAttack.Tick(direction, Time.deltaTime))
            {
                return;
            }

            // Lightweight separation prevents a whole wave collapsing into a single point.
            Vector2 separation = Vector2.zero;
            foreach (var other in game.Enemies)
            {
                if (other == this || !other.Alive)
                {
                    continue;
                }

                Vector2 delta = Position - other.Position;
                float sq = delta.sqrMagnitude;
                if (sq > .001f && sq < (Radius + other.Radius) * (Radius + other.Radius))
                {
                    separation += delta.normalized * .7f;
                }
            }
            transform.position += (Vector3)(Vector2.ClampMagnitude(direction.normalized + separation, 1.3f) * speed * Time.deltaTime);
            if (game.battlefield)
            {
                transform.position = game.battlefield.ClampEnemy(transform.position, Radius);
            }
            if (!HuntsKnight && direction.sqrMagnitude < (Radius + .35f) * (Radius + .35f))
            {
                if (ally)
                {
                    if (allyAttackCooldown <= 0)
                    {
                        animationView?.Swing();
                        ally.TakeDamage(10);
                        game.Feedback?.Slash(ally.Position, lookDirection);
                        allyAttackCooldown = .9f;
                    }
                }
                else
                {
                    animationView?.Swing();
                    int beforeHit = game.Player.Health;
                    game.Player.Damage(10);
                    if (game.Player.Health < beforeHit)
                    {
                        game.Feedback?.Slash(game.Player.Position, lookDirection);
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (Alive && game.Running)
            {
                animationView?.Render(Position, lookDirection, targetRangeSquared, specialAttack, Time.deltaTime);
            }
        }

        public void ReceiveSkillHit(SkillCaster source, SkillHitFrame hit, float damage)
        {
            if (Alive && game.Running && damage > 0f)
            {
                Vector2 fromCaster = Position - (Vector2)source.transform.position;
                Hit(damage, fromCaster.normalized);
            }
        }

        public DamageResult Hit(float damage, Vector2 direction)
        {
            if (!Alive)
            {
                return new DamageResult(0, false);
            }

            damage = Mathf.Max(0, damage);
            float applied = Mathf.Min(health, damage);
            health -= damage;
            flash = .075f;
            if (specialAttack == null || !specialAttack.WindingUp)
            {
                transform.position += (Vector3)(direction * .10f);
            }
            if (health > 0)
            {
                if (applied > 0)
                {
                    animationView?.Recoil(direction);
                }
                return new DamageResult(applied, false);
            }

            Alive = false;
            game.Killed(this, reward);
            if (game.Feedback != null)
            {
                game.Feedback.Defeat(Position, direction, Radius);
            }
            else
            {
                game.Pulse(Position, color, Radius * 2);
            }
            Destroy(gameObject);
            return new DamageResult(applied, true);
        }
    }
}
