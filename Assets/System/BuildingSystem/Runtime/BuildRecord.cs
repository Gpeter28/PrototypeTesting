using UnityEngine;

namespace Peter28.System.BuildingSystem
{
    [global::System.Serializable]
    public sealed class BuildRecord
    {
        public int Format;
        public BuildKind Kind;
        public Vector3Int Cell;
        public int Rotation;

        public BuildRecord(BuildKind kind, Vector3Int cell, int rotation)
        {
            Format = 1;
            Kind = kind;
            Cell = cell;
            Rotation = ((rotation % 4) + 4) % 4;
        }
    }
}
