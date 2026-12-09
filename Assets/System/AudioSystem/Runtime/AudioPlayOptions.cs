using UnityEngine;

namespace Peter28.System.AudioSystem
{
    /// <summary>Copied at submission. Owner lifetime and emitter position are independent.</summary>
    public sealed class AudioPlayOptions
    {
        public AudioChannel Channel { get; set; } = AudioChannel.Sfx;
        public float Volume { get; set; } = 1f;
        public float Pitch { get; set; } = 1f;
        public bool Loop { get; set; }
        public bool Spatial { get; set; }
        public Vector3 Position { get; set; }
        public Transform Follow { get; set; }
        public Object Owner { get; set; }
        public float MinDistance { get; set; } = 1f;
        public float MaxDistance { get; set; } = 30f;
        public int Priority { get; set; } = 128;
        public float MaxStartDelay { get; set; } = -1f;
        public string DebugName { get; set; }

        internal AudioPlayOptions Copy()
        {
            return (AudioPlayOptions)MemberwiseClone();
        }
    }
}
