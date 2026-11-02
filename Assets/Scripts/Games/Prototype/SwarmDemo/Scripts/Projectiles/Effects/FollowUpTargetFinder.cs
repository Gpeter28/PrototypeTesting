using System.Collections.Generic;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public static class FollowUpTargetFinder
    {
        public static EnemyAgent FindNearest(List<EnemyAgent> enemies, Vector2 origin, float range, CombatTeam team, int excludedTarget)
        {
            EnemyAgent nearest = null;
            float bestDistance = range * range;
            foreach (var enemy in enemies)
            {
                if (!enemy || !enemy.Alive || enemy.Team == team || enemy.SpawnId == excludedTarget)
                {
                    continue;
                }

                float distance = (enemy.Position - origin).sqrMagnitude;
                if (distance > bestDistance)
                {
                    continue;
                }

                if (nearest && distance == bestDistance && enemy.SpawnId > nearest.SpawnId)
                {
                    continue;
                }

                nearest = enemy;
                bestDistance = distance;
            }

            return nearest;
        }
    }
}
