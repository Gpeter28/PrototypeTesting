using System;
using UnityEngine;

namespace Peter28.System.FogOfWarSystem
{
    /// <summary>
    /// 单层 XZ 高度网格，每个格子的数据分散存放在使用同一个索引的数组中。
    /// 注意：一个网格格子不是场景中的一个方块，场景方块可以覆盖多个格子。
    /// 本实现没有 Red Blob 网页中的 Block/Square 障碍类型，也不执行其角度扫描算法。
    /// </summary>
    public sealed class FogGrid
    {
        // [FOW-1] 网格定义：Origin 是地图最小 XZ 角点，CellSize 是每格的世界尺寸。
        // Origin.y 存的是世界 Z，而不是世界高度；高度记录在 Ground 中。
        public int Width { get; }
        public int Depth { get; }
        public float CellSize { get; }
        public Vector2 Origin { get; }
        // [FOW-2] 同一个格子统一使用 index = x + z * Width 读取以下数据。
        // Blocked：有没有挡视线的墙；Visible：现在能否看到；Explored：以前是否看到过。
        public float[] Ground { get; }
        public float[] OccluderTop { get; }
        public bool[] Blocked { get; }
        public bool[] Visible { get; }
        public bool[] Explored { get; }
        public float[] Strength { get; }

        public FogGrid(int width, int depth, float cellSize, Vector2 origin)
        {
            if (width < 1 || depth < 1 || cellSize <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            Width = width;
            Depth = depth;
            CellSize = cellSize;
            Origin = origin;
            int count = width * depth;
            Ground = new float[count];
            OccluderTop = new float[count];
            Blocked = new bool[count];
            Visible = new bool[count];
            Explored = new bool[count];
            Strength = new float[count];
        }

        public bool Contains(int x, int z)
        {
            return x >= 0 && z >= 0 && x < Width && z < Depth;
        }

        public bool WorldToCell(Vector3 point, out int x, out int z)
        {
            // [FOW-3] “获得某个 Square/格子”的入口：世界位置 -> 地图局部距离 -> 整数格坐标。
            // 必须先检查返回值，再使用 x + z * Width 访问数组；地图外的坐标可能是负数。
            x = Mathf.FloorToInt((point.x - Origin.x) / CellSize);
            z = Mathf.FloorToInt((point.z - Origin.y) / CellSize);
            return Contains(x, z);
        }

        public Vector3 CellCenter(int x, int z, float offset = 0f)
        {
            // [FOW-4] 反向转换：已知格坐标，求用于视线采样或绘制 Gizmo 的世界中心点。
            // +0.5 表示格子中心；调用前应使用 Contains 确认坐标有效。
            return new Vector3(Origin.x + (x + 0.5f) * CellSize,
                Ground[x + z * Width] + offset, Origin.y + (z + 0.5f) * CellSize);
        }

        public void BeginVisibility()
        {
            // [FOW-9] 每轮重新计算“当前可见”，但不清空“曾经探索”。
            Array.Clear(Visible, 0, Visible.Length);
            Array.Clear(Strength, 0, Strength.Length);
        }

        public void ClearExploration()
        {
            Array.Clear(Explored, 0, Explored.Length);
        }
    }
}
