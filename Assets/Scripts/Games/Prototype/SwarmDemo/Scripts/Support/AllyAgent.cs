using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class AllyAgent : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Transform weaponPivot;
        private DemoGame game;
        private UpgradeDefinition definition;
        private Vector2 rallyPoint;
        private float cooldown;
        private float flash;
        private Color color;
        public float Health { get; private set; }
        public bool Alive { get; private set; }
        public UpgradeKind Kind { get; private set; }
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
        }

        private void Update()
        {
            if (!Alive || !game.Running)
            {
                return;
            }
            cooldown -= Time.deltaTime;
            flash -= Time.deltaTime;
            body.color = flash > 0 ? Color.white : color;
            var target = game.FindTarget(Position, 36);
            Vector2 goal = target ? target.Position : rallyPoint;
            Vector2 direction = goal - Position;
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
            if (direction.sqrMagnitude > .001f)
            {
                weaponPivot.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            }
            if (target && direction.magnitude <= definition.supportRange + target.Radius && cooldown <= 0)
            {
                cooldown = Mathf.Max(.05f, definition.attackInterval);
                SupportAttack.Fire(game, definition, transform, Position + direction.normalized * .45f, target);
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
            if (Health <= 0)
            {
                Alive = false;
                game.supportDirector.Allies.Remove(this);
                game.Pulse(Position, color, .9f);
                Destroy(gameObject);
            }
        }
    }
}
