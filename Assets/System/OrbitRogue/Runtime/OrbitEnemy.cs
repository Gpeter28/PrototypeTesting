using Peter28.System.SkillSystem;
using UnityEngine;

namespace Peter28.System.OrbitRogue
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class OrbitEnemy : MonoBehaviour, ISkillHitReceiver
    {
        public OrbitGame Game;
        public OrbitActorView View;
        public bool Elite;
        public int Health = 50;
        private CharacterController controller;
        private float nextAttack;
        private float strikeAt;
        private Vector3 strikePosition;
        private Vector3 knockback;
        private bool windingUp;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            nextAttack = Time.time + 1f;
        }

        private void Update()
        {
            if (Game == null || !Game.IsRunning)
            {
                View.Speed = 0f;
                return;
            }
            Vector3 delta = Game.Player.transform.position - transform.position;
            delta.y = 0f;
            View.Facing = delta.normalized;
            if (windingUp)
            {
                View.Speed = 0f;
                if (Time.time >= strikeAt)
                {
                    windingUp = false;
                    if (Vector3.Distance(Game.Player.transform.position, strikePosition) < (Elite ? 2.5f : 1.6f))
                    {
                        Game.Player.Hit(Elite ? 22 : 12);
                    }
                    Game.Effect(strikePosition, Elite ? 2.5f : 1.6f, new Color(1f, 0.25f, 0.16f));
                    nextAttack = Time.time + 1.1f;
                }
            }
            else if (delta.magnitude < (Elite ? 2.4f : 1.7f) && Time.time >= nextAttack)
            {
                windingUp = true;
                strikeAt = Time.time + 0.65f;
                strikePosition = Game.Player.transform.position;
                Game.Effect(strikePosition, Elite ? 2.5f : 1.6f, new Color(1f, 0.55f, 0.12f), 0.65f);
            }
            else
            {
                Vector3 velocity = delta.magnitude > 1.2f ? delta.normalized * (Elite ? 2.1f : 2.8f) : Vector3.zero;
                controller.Move((velocity + knockback + Vector3.down * 5f) * Time.deltaTime);
                View.Speed = velocity.magnitude;
            }
            knockback = Vector3.Lerp(knockback, Vector3.zero, Time.deltaTime * 12f);
        }

        public void Hit(int damage, Vector3 direction)
        {
            Health -= damage;
            knockback = direction * 10f;
            View.Flash();
            if (Health <= 0)
            {
                Game.Enemies.Remove(this);
                Game.Effect(transform.position, 0.6f, new Color(1f, 0.8f, 0.25f));
                Destroy(gameObject);
            }
        }

        public void ReceiveSkillHit(SkillCaster source, SkillHitFrame hit, float damage)
        {
            if (Game == null || !Game.IsRunning || Health <= 0 || damage <= 0f)
            {
                return;
            }
            Vector3 direction = transform.position - source.transform.position;
            direction.y = 0f;
            Hit(Mathf.CeilToInt(damage), direction.normalized);
        }
    }
}
