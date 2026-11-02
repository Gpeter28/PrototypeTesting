using UnityEngine;

namespace Peter28.System.FogOfWarSystem
{
    /// <summary>
    /// [FOW-7] 网格 DDA 视线检测：按经过顺序检查格子，与网页的角度扫描是不同算法。
    /// 共同目标是判断观察者到目标之间是否存在遮挡。
    /// </summary>
    public static class FogLineOfSight
    {
        public static bool IsClear(FogGrid grid, Vector3 eye, Vector3 target,
            bool useHeight, bool revealTargetColumn = false)
        {
            if (!grid.WorldToCell(eye, out int x, out int z)
                || !grid.WorldToCell(target, out int targetX, out int targetZ))
            {
                return false;
            }

            // [FOW-7A] 把观察者与目标映射到格坐标，准备 X/Z 两个方向的跨格时间。
            // 线段参数 t 从 0（眼睛）到 1（目标），并非按固定米数盲目采样。
            int startX = x;
            int startZ = z;
            float dx = target.x - eye.x;
            float dz = target.z - eye.z;
            int stepX = dx > 0f ? 1 : -1;
            int stepZ = dz > 0f ? 1 : -1;
            float deltaX = Mathf.Abs(dx) > 0.00001f ? grid.CellSize / Mathf.Abs(dx) : float.PositiveInfinity;
            float deltaZ = Mathf.Abs(dz) > 0.00001f ? grid.CellSize / Mathf.Abs(dz) : float.PositiveInfinity;
            float boundaryX = grid.Origin.x + (x + (stepX > 0 ? 1 : 0)) * grid.CellSize;
            float boundaryZ = grid.Origin.y + (z + (stepZ > 0 ? 1 : 0)) * grid.CellSize;
            float nextX = float.IsInfinity(deltaX) ? float.PositiveInfinity : (boundaryX - eye.x) / dx;
            float nextZ = float.IsInfinity(deltaZ) ? float.PositiveInfinity : (boundaryZ - eye.z) / dz;
            // nextX/nextZ：下一条 X/Z 格线对应的 t；deltaX/deltaZ：跨一格增加多少 t。
            float entered = 0f;

            for (int iteration = 0; iteration <= grid.Width + grid.Depth + 2; iteration++)
            {
                bool isTarget = x == targetX && z == targetZ;
                float exited = Mathf.Min(1f, Mathf.Min(nextX, nextZ));
                bool isStart = x == startX && z == startZ;
                // [FOW-7B] entered/exited 描述视线在当前格子内的那一段。中途被挡立即结束。
                if (!isStart && !(isTarget && revealTargetColumn)
                    && Blocks(grid, x, z, eye.y, target.y, entered, exited, useHeight))
                {
                    return false;
                }

                // The endpoint may sit on a grid edge and belong to the adjacent column.
                // Stop at t=1 instead of stepping beyond the finite sight segment.
                if (isTarget || exited >= 1f - 0.000001f)
                {
                    return true;
                }

                // [FOW-7C] 谁的格线先到，就沿哪个轴进入下一格；同时到达表示经过格子角点。
                if (Mathf.Abs(nextX - nextZ) < 0.00001f)
                {
                    // A diagonal cannot see through the touching corners of two walls.
                    if (Blocks(grid, x + stepX, z, eye.y, target.y, exited, exited, useHeight)
                        || Blocks(grid, x, z + stepZ, eye.y, target.y, exited, exited, useHeight))
                    {
                        return false;
                    }

                    x += stepX;
                    z += stepZ;
                    nextX += deltaX;
                    nextZ += deltaZ;
                }
                else if (nextX < nextZ)
                {
                    x += stepX;
                    nextX += deltaX;
                }
                else
                {
                    z += stepZ;
                    nextZ += deltaZ;
                }

                entered = exited;
                if (!grid.Contains(x, z))
                {
                    return false;
                }
            }

            return false;
        }

        private static bool Blocks(FogGrid grid, int x, int z, float eyeY,
            float targetY, float enter, float exit, bool useHeight)
        {
            if (!grid.Contains(x, z))
            {
                return true;
            }

            int index = x + z * grid.Width;
            // [FOW-7D] 第一版的规则：只读二维阻挡标记，墙的实际高度不参与判断。
            if (!useHeight)
            {
                return grid.Blocked[index];
            }

            // [FOW-7E] 第二版的规则：格子视为向下实心柱，比较柱顶与这段视线的最低高度。
            // 视线从矮墙上方经过时不阻挡；山脊高过视线时会阻挡。
            float top = Mathf.Max(grid.Ground[index], grid.OccluderTop[index]);
            float lowestRay = Mathf.Min(Mathf.Lerp(eyeY, targetY, enter), Mathf.Lerp(eyeY, targetY, exit));
            return top > lowestRay + 0.02f;
        }
    }
}
