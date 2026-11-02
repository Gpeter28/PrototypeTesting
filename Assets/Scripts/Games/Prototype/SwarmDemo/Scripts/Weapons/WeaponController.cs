using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class WeaponController : MonoBehaviour
    {
        DemoGame game;
        Transform gun;
        float cooldown;
        public void Initialize(DemoGame owner, Transform pivot)
        {
            game = owner;
            gun = pivot;
        }

        void Update()
        {
            if (!game || !game.Running)
            {
                return;
            }

            cooldown -= Time.deltaTime;
            var target = game.FindTarget(transform.position, game.Weapon.Range);
            if (!target)
            {
                return;
            }

            Vector2 direction = (target.Position - (Vector2)transform.position).normalized;
            gun.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            if (cooldown > 0)
            {
                return;
            }

            cooldown = game.Weapon.Interval;
            var context = game.Weapon.Snapshot(transform);
            for (int i = 0; i < game.Weapon.ShotCount; i++)
            {
                var shotDirection = ShotPattern.Rotate(direction, ShotPattern.Angle(i, game.Weapon.ShotCount, game.Weapon.Spread));
                game.ProjectileSpawner.Spawn(new SpawnRequest((Vector2)transform.position + direction * .65f, shotDirection, context));
            }

            game.Sound(740, .035f, .025f);
        }
    }
}
