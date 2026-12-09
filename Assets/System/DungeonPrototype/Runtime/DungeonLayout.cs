using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.DungeonPrototype
{
    internal sealed class DungeonLayout
    {
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down
        };

        public List<DungeonRoom> Rooms { get; } = new List<DungeonRoom>();
        public DungeonRoom Boss { get; private set; }

        public DungeonLayout(int count, global::System.Random random)
        {
            var occupied = new HashSet<Vector2Int>();
            var start = new DungeonRoom(Vector2Int.zero, 0);
            start.Cleared = true;
            Rooms.Add(start);
            occupied.Add(start.Cell);
            var candidates = new List<(DungeonRoom parent, Vector2Int direction)>();
            for (int i = 1; i < count; i++)
            {
                candidates.Clear();
                for (int j = 0; j < Rooms.Count; j++)
                {
                    if ((i > 1 && j == 0) || (i <= 3 && i > 1 && j != 1))
                    {
                        continue;
                    }
                    DungeonRoom room = Rooms[j];
                    foreach (Vector2Int direction in Directions)
                    {
                        if (!occupied.Contains(room.Cell + direction))
                        {
                            candidates.Add((room, direction));
                        }
                    }
                }
                var (parent, step) = candidates[random.Next(candidates.Count)];
                var next = new DungeonRoom(parent.Cell + step, parent.Depth + 1);
                Rooms.Add(next);
                occupied.Add(next.Cell);
                parent.Exits.Add(step);
                next.Exits.Add(-step);
                if (Boss == null || next.Depth > Boss.Depth)
                {
                    Boss = next;
                }
            }
        }
    }
}
