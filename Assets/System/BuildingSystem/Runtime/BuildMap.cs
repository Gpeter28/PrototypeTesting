using System.Collections.Generic;

namespace Peter28.System.BuildingSystem
{
    [global::System.Serializable]
    public sealed class BuildMap
    {
        public int Version = 1;
        public List<BuildRecord> Pieces = new List<BuildRecord>();
    }
}
