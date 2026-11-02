using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public static class SupportAttack
    {
        public static void Fire(DemoGame game, UpgradeDefinition definition, Transform owner, Vector2 origin, EnemyAgent target)
        {
            if (!game.Running || !target || !target.Alive)
            {
                return;
            }
            if (definition.attackMode == SupportAttackMode.Lightning)
            {
                ChainLightningAttack.Fire(game, definition, origin, target);
                return;
            }
            if (definition.attackMode == SupportAttackMode.Melee)
            {
                Vector2 center = target.Position;
                target.Hit(definition.supportDamage, (center - origin).normalized);
                if (definition.areaRadius > 0)
                {
                    AreaDamage.Apply(game, center, definition.areaRadius, definition.supportDamage, target);
                }
                game.Pulse(center, definition.accent, definition.areaRadius > 0 ? definition.areaRadius * 2 : .65f);
                return;
            }
            float distance = definition.supportRange + 3;
            var context = new ProjectileContext(owner, CombatTeam.Player, definition.supportDamage,
                definition.projectileSpeed, distance / Mathf.Max(.1f, definition.projectileSpeed), distance,
                0, 0, 1, new StraightTrajectory(), definition.supportProjectileSprite, definition.accent,
                blastRadius: definition.attackMode == SupportAttackMode.Explosion ? definition.areaRadius : 0,
                size: definition.projectileSize);
            game.ProjectileSpawner.Spawn(new SpawnRequest(origin, target.Position - origin, context));
        }
    }
}
