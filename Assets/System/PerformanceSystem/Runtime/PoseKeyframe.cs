using UnityEngine;

namespace Peter28.System.PerformanceSystem
{
    [global::System.Serializable]
    public sealed class PoseKeyframe
    {
        [Min(0f)] public float Time;
        public Vector3 Position;
        public Vector3 EulerAngles;
    }
}
