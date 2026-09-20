using global::System.Collections.Generic;

namespace Peter28.System.PerformanceSystem
{
    [global::System.Serializable]
    public sealed class PerformanceSequenceData
    {
        public float Duration;
        public List<PoseTrack> Tracks;
    }
}
