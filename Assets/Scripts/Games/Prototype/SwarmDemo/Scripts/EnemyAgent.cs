using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class EnemyAgent : MonoBehaviour
    {
        DemoGame game;
        [SerializeField] private SpriteRenderer body;
        Color color;
        float health;
        float speed;
        float flash;
        int reward;
        private float allyAttackCooldown;
        public int SpawnId { get; private set; }
        public float Radius { get; private set; }
        public bool Alive { get; private set; }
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
        }
        void Update()
        {
            if (!Alive || !game.Running)
            {
                return;
            }

            Vector2 direction = game.Player.Position - Position;
            AllyAgent ally = game.supportDirector ? game.supportDirector.FindClosestAlly(Position, direction.magnitude) : null;
            if (ally)
            {
                direction = ally.Position - Position;
            }
            allyAttackCooldown -= Time.deltaTime;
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
            if (direction.sqrMagnitude < (Radius + .35f) * (Radius + .35f))
            {
                if (ally)
                {
                    if (allyAttackCooldown <= 0)
                    {
                        ally.TakeDamage(10);
                        allyAttackCooldown = .9f;
                    }
                }
                else
                {
                    game.Player.Damage(10);
                }
            }

            flash -= Time.deltaTime;
            body.color = flash > 0 ? Color.white : color;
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
            transform.position += (Vector3)(direction * .10f);
            if (health > 0)
            {
                return new DamageResult(applied, false);
            }

            Alive = false;
            game.Killed(this, reward);
            game.Pulse(Position, color, Radius * 2);
            Destroy(gameObject);
            return new DamageResult(applied, true);
        }
    }
}
