using System.Collections.Generic;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public static class ProjectileCollision
    {
        public static void Collect(Vector2 start, Vector2 end, List<EnemyAgent> enemies, ProjectileContext context, ProjectileState state, List<ProjectileContact> contacts)
        {
            contacts.Clear();
            foreach (var enemy in enemies)
            {
                if (!enemy || !enemy.Alive || enemy.Team == context.Team || state.HitTargets.Contains(enemy.SpawnId))
                {
                    continue;
                }

                if (SegmentHit(start, end, enemy.Position, enemy.Radius + .08f, out float fraction))
                {
                    contacts.Add(new ProjectileContact(enemy, fraction));
                }
            }

            contacts.Sort((a, b) => a.Fraction.CompareTo(b.Fraction));
        }

        // 整段检测，避免高速子弹穿过碰撞体；命中顺序由进入目标的时间排序。
        public static bool SegmentHit(Vector2 start, Vector2 end, Vector2 center, float radius, out float t)
        {
            Vector2 d = end - start, f = start - center;
            float a = Vector2.Dot(d, d), c = Vector2.Dot(f, f) - radius * radius;
            t = 0;
            if (c <= 0)
            {
                return true;
            }

            if (a < .000001f)
            {
                return false;
            }

            float b = 2 * Vector2.Dot(f, d), discriminant = b * b - 4 * a * c;
            if (discriminant < 0)
            {
                return false;
            }

            t = (-b - Mathf.Sqrt(discriminant)) / (2 * a);
            return t >= 0 && t <= 1;
        }
    }
}
