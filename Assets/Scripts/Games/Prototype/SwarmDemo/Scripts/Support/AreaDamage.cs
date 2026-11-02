using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public static class AreaDamage
    {
        public static int Apply(DemoGame game, Vector2 center, float radius, float damage, EnemyAgent excluded = null)
        {
            int count = 0;
            // 命中可能移除敌人，使用独立数组遍历，避免集合修改和跳项。
            var targets = game.Enemies.ToArray();
            foreach (var enemy in targets)
            {
                if (!enemy || !enemy.Alive || enemy == excluded)
                {
                    continue;
                }
                if (Vector2.Distance(center, enemy.Position) <= radius + enemy.Radius)
                {
                    enemy.Hit(damage, (enemy.Position - center).normalized);
                    count++;
                }
            }
            return count;
        }
    }
}
