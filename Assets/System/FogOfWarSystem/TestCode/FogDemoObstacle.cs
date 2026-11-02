using UnityEngine;

namespace Peter28.System.FogOfWarSystem
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class FogDemoObstacle : MonoBehaviour
    {
        public void Rasterize(FogGrid grid)
        {
            // [FOW-5A] 场景中的墙/方块从这里进入迷雾系统：读取 BoxCollider 的世界 AABB。
            // 网页示例将方块拆成四条线段；本实现则把其 XZ 占地范围转换为一批阻挡格子。
            // 这里使用 bounds，而非 localScale，因此会考虑父级缩放；旋转后会保守扩大。
            Bounds bounds = GetComponent<BoxCollider>().bounds;
            int minX = Mathf.Max(0, Mathf.FloorToInt((bounds.min.x - grid.Origin.x) / grid.CellSize));
            int minZ = Mathf.Max(0, Mathf.FloorToInt((bounds.min.z - grid.Origin.y) / grid.CellSize));
            // 最大边界向内偏移，避免方块恰好贴着格线时，把外侧相邻格子也标记为墙。
            int maxX = Mathf.Min(grid.Width - 1, Mathf.FloorToInt((bounds.max.x - grid.Origin.x - 0.001f) / grid.CellSize));
            int maxZ = Mathf.Min(grid.Depth - 1, Mathf.FloorToInt((bounds.max.z - grid.Origin.y - 0.001f) / grid.CellSize));
            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int index = x + z * grid.Width;
                    // [FOW-5B] 一个场景方块可以写入多个格子，不需要为这些格子创建 GameObject。
                    grid.Blocked[index] = true;
                    grid.OccluderTop[index] = Mathf.Max(grid.OccluderTop[index], bounds.max.y);
                }
            }
        }
    }
}
