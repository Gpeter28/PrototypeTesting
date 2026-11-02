using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class TowerWeapon : MonoBehaviour
    {
        [SerializeField] private Transform turret;
        [SerializeField] private Transform muzzle;
        private DemoGame game;
        private UpgradeDefinition definition;
        private float cooldown;
        public int ShotsFired { get; private set; }

        public void Initialize(DemoGame owner, UpgradeDefinition data)
        {
            game = owner;
            definition = data;
        }

        private void Update()
        {
            if (!game || !game.Running)
            {
                return;
            }
            cooldown -= Time.deltaTime;
            var target = game.FindTarget(transform.position, definition.supportRange);
            if (!target)
            {
                return;
            }
            Vector2 direction = target.Position - (Vector2)transform.position;
            turret.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            if (cooldown > 0)
            {
                return;
            }
            cooldown = Mathf.Max(.05f, definition.attackInterval);
            SupportAttack.Fire(game, definition, transform, muzzle.position, target);
            ShotsFired++;
        }
    }
}
