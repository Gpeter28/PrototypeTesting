using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public static class SupportAttack
    {
        public static bool Fire(DemoGame game, UpgradeDefinition definition, Transform owner, Vector2 origin, EnemyAgent target)
        {
            if (!game.Running || !target || !target.Alive)
            {
                return false;
            }
            if (definition.attackMode == SupportAttackMode.Lightning)
            {
                return ChainLightningAttack.Fire(game, definition, origin, target) > 0;
            }
            if (definition.attackMode == SupportAttackMode.Melee)
            {
                Vector2 center = target.Position;
                Vector2 direction = (center - origin).normalized;
                var damage = target.Hit(definition.supportDamage, direction);
                if (definition.areaRadius > 0)
                {
                    AreaDamage.Apply(game, center, definition.areaRadius, definition.supportDamage, target);
                }
                if (game.Feedback)
                {
                    if (damage.AppliedDamage > 0f)
                    {
                        game.Feedback.Slash(center, direction, definition.areaRadius > 0f);
                    }
                }
                else
                {
                    game.Pulse(center, definition.accent, definition.areaRadius > 0 ? definition.areaRadius * 2 : .65f);
                }
                return damage.AppliedDamage > 0f;
            }
            float distance = definition.supportRange + 3;
            var context = new ProjectileContext(owner, CombatTeam.Player, definition.supportDamage,
                definition.projectileSpeed, distance / Mathf.Max(.1f, definition.projectileSpeed), distance,
                0, 0, 1, new StraightTrajectory(), definition.supportProjectileSprite, definition.accent,
                blastRadius: definition.attackMode == SupportAttackMode.Explosion ? definition.areaRadius : 0,
                size: definition.projectileSize);
            Vector2 aim = target.Position - origin;
            var projectile = game.ProjectileSpawner.Spawn(new SpawnRequest(origin, aim, context));
            if (projectile && game.Feedback && definition.attackMode != SupportAttackMode.Explosion)
            {
                game.Feedback.Loose(origin, aim);
            }
            return projectile != null;
        }
    }
}
