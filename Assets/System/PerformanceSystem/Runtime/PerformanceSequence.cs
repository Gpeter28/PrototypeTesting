using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.PerformanceSystem
{
    [CreateAssetMenu(menuName = "Peter28/Performance/Sequence")]
    public sealed class PerformanceSequence : ScriptableObject
    {
        [Min(0.1f)] public float Duration = 10f;
        public List<PoseTrack> Tracks = new List<PoseTrack>();

        public bool TryValidate(out string error)
        {
            error = null;
            if (!IsFinite(Duration) || Duration < 0.1f || Tracks == null)
            {
                error = "Duration must be finite and at least 0.1 seconds.";
                return false;
            }
            HashSet<string> bindings = new HashSet<string>();
            foreach (PoseTrack track in Tracks)
            {
                if (track == null || string.IsNullOrWhiteSpace(track.BindingId) || !bindings.Add(track.BindingId) || track.Keys == null)
                {
                    error = "Tracks need unique nonempty binding IDs and valid keys.";
                    return false;
                }
                HashSet<float> times = new HashSet<float>();
                foreach (PoseKeyframe key in track.Keys)
                {
                    if (key == null || !IsFinite(key.Time) || key.Time < 0f || key.Time > Duration || !times.Add(key.Time) || !IsFinite(key.Position) || !IsFinite(key.EulerAngles))
                    {
                        error = "Invalid or duplicate keyframe on " + track.BindingId;
                        return false;
                    }
                }
            }
            return true;
        }

        public float LastKeyTime()
        {
            float time = 0.1f;
            foreach (PoseTrack track in Tracks)
            {
                foreach (PoseKeyframe key in track.Keys)
                {
                    time = Mathf.Max(time, key.Time);
                }
            }
            return time;
        }

        public static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }
    }
}
