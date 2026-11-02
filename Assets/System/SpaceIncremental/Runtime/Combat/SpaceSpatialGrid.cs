using global::System.Collections.Generic;
using Unity.Mathematics;

namespace Peter28.System.SpaceIncremental
{
    internal sealed class SpaceSpatialGrid
    {
        private const float CellSize = 2f;
        private readonly Dictionary<long, List<int>> cells = new Dictionary<long, List<int>>();
        private readonly Stack<List<int>> spareCells = new Stack<List<int>>();

        public int CellCount
        {
            get
            {
                return cells.Count;
            }
        }

        public void Clear()
        {
            foreach (List<int> cell in cells.Values)
            {
                cell.Clear();
                spareCells.Push(cell);
            }
            cells.Clear();
        }

        public void Add(float2 position, int index)
        {
            int x = (int)math.floor(position.x / CellSize);
            int y = (int)math.floor(position.y / CellSize);
            long key = Key(x, y);
            if (!cells.TryGetValue(key, out List<int> cell))
            {
                cell = spareCells.Count > 0 ? spareCells.Pop() : new List<int>(8);
                cells.Add(key, cell);
            }
            cell.Add(index);
        }

        public void Collect(float2 minimum, float2 maximum, List<int> results)
        {
            results.Clear();
            int minX = (int)math.floor(minimum.x / CellSize);
            int minY = (int)math.floor(minimum.y / CellSize);
            int maxX = (int)math.floor(maximum.x / CellSize);
            int maxY = (int)math.floor(maximum.y / CellSize);
            long cellVisits = ((long)maxX - minX + 1) * ((long)maxY - minY + 1);

            // Very long sweeps inspect occupied buckets instead of walking millions of empty cells.
            if (cellVisits > cells.Count * 2L + 16L)
            {
                foreach (KeyValuePair<long, List<int>> entry in cells)
                {
                    int x = (int)(entry.Key >> 32);
                    int y = unchecked((int)entry.Key);
                    if (x >= minX && x <= maxX && y >= minY && y <= maxY)
                    {
                        results.AddRange(entry.Value);
                    }
                }
                return;
            }

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    if (cells.TryGetValue(Key(x, y), out List<int> cell))
                    {
                        results.AddRange(cell);
                    }
                }
            }
        }

        private static long Key(int x, int y)
        {
            return ((long)x << 32) | (uint)y;
        }
    }
}
