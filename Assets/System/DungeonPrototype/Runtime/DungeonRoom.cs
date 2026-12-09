using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.DungeonPrototype
{
    internal sealed class DungeonRoom
    {
        public Vector2Int Cell { get; }
        public int Depth { get; }
        public List<Vector2Int> Exits { get; } = new List<Vector2Int>();
        public List<GameObject> Gates { get; } = new List<GameObject>();
        public bool Cleared { get; set; }

        public DungeonRoom(Vector2Int cell, int depth)
        {
            Cell = cell;
            Depth = depth;
        }
    }
}
