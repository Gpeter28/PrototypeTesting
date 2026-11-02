using System.Collections.Generic;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public static class ChainLightningAttack
    {
        public static int Fire(DemoGame game, UpgradeDefinition definition, Vector2 origin, EnemyAgent first)
        {
            var visited = new HashSet<EnemyAgent>();
            var target = first;
            float damage = definition.supportDamage;
            for (int i = 0; i < definition.chainTargets && target && target.Alive; i++)
            {
                Vector2 position = target.Position;
                visited.Add(target);
                game.supportDirector.ShowLightning(origin, position);
                target.Hit(damage, (position - origin).normalized);
                origin = position;
                damage *= definition.chainDamageMultiplier;
                target = null;
                float nearest = definition.chainRange * definition.chainRange;
                foreach (var candidate in game.Enemies)
                {
                    if (!candidate || !candidate.Alive || visited.Contains(candidate))
                    {
                        continue;
                    }
                    float squared = (candidate.Position - origin).sqrMagnitude;
                    if (squared <= nearest)
                    {
                        nearest = squared;
                        target = candidate;
                    }
                }
            }
            return visited.Count;
        }
    }
}
