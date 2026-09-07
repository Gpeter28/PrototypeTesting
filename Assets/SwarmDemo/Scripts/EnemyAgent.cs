using UnityEngine;

namespace SwarmDemo
{
    public sealed class EnemyAgent : MonoBehaviour
    {
        DemoGame game;
        SpriteRenderer body;
        Color color;
        float health;
        float speed;
        float flash;
        int reward;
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
            color = kind == 2 ? new Color(.78f, .38f, .96f) : kind == 1 ? new Color(1, .72f, .3f) : DemoVisuals.Orange;
            DemoVisuals.Sprite("Shadow", transform, game.disc, new Vector2(.1f, -.13f), Vector2.one * Radius * 2.2f, new Color(0, 0, 0, .45f), 1);
            body = DemoVisuals.Sprite("Body", transform, kind == 1 ? game.diamond : game.disc, Vector2.zero, Vector2.one * Radius * 2, color, 3);
            DemoVisuals.Sprite("Eye", transform, game.square, new Vector2(0, .06f), new Vector2(Radius, .1f), new Color(.16f, .06f, .1f), 4);
        }

        void Update()
        {
            if (!Alive || !game.Running)
            {
                return;
            }

            Vector2 direction = game.Player.Position - Position;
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
            if (direction.sqrMagnitude < (Radius + .35f) * (Radius + .35f))
            {
                game.Player.Damage(10);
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
