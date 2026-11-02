using global::System.Collections.Generic;

namespace Peter28.System.CinematicSystem
{
    [global::System.Serializable]
    public sealed class CinematicSequenceData
    {
        public float Duration;
        public List<PoseTrack> Tracks;
    }
}
