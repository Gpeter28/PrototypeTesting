using UnityEngine;

namespace Peter28.System.FogOfWarSystem
{
    public static class FogVisibility
    {
        // 参考关系：Red Blob 的文章提供“视线被最近障碍截断、结果限制在半径内”的思路。
        // https://www.redblobgames.com/articles/visibility/
        // 本文件没有移植文章的线段端点排序、角度扫描或可见三角形生成代码。
        public static void Reveal(FogGrid grid, Vector3 eye, float radius,
            float radialFeather, bool useHeight)
        {
            if (!grid.WorldToCell(eye, out int centerX, out int centerZ) || radius <= 0f)
            {
                return;
            }

            // [FOW-6A] 半径换算成格数，先得到候选方形范围；它只是循环边界，不是障碍 Square。
            int cells = Mathf.CeilToInt(radius / grid.CellSize);
            int minX = Mathf.Max(0, centerX - cells);
            int maxX = Mathf.Min(grid.Width - 1, centerX + cells);
            int minZ = Mathf.Max(0, centerZ - cells);
            int maxZ = Mathf.Min(grid.Depth - 1, centerZ + cells);
            float feather = Mathf.Clamp(radialFeather, 0.01f, radius);

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector3 target = grid.CellCenter(x, z, 0.35f);
                    float distance = Vector2.Distance(new Vector2(eye.x, eye.z), new Vector2(target.x, target.z));
                    // [FOW-6B] 将候选方形裁成圆形，再检查“眼睛 -> 格子中心”是否被墙挡住。
                    // true 表示允许揭开目标格本身：第一面墙能被看到，但墙后格子仍会被它挡住。
                    if (distance > radius || !FogLineOfSight.IsClear(grid, eye, target, useHeight, true))
                    {
                        continue;
                    }

                    int index = x + z * grid.Width;
                    // [FOW-8] 检查通过后写入当前可见与探索记忆；多观察者只增加，不互相清空。
                    grid.Visible[index] = true;
                    grid.Explored[index] = true;
                    float strength = Mathf.SmoothStep(0f, 1f, (radius - distance) / feather);
                    // 半径外缘的渐变属于画面强度，不改变上面的 Visible 逻辑结果。
                    grid.Strength[index] = Mathf.Max(grid.Strength[index], strength);
                }
            }
        }
    }
}
