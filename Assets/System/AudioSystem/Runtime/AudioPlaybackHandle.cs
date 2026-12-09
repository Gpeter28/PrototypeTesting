using global::System;

namespace Peter28.System.AudioSystem
{
    /// <summary>A process-wide unique request ID, available before loading finishes.</summary>
    public readonly struct AudioPlaybackHandle : IEquatable<AudioPlaybackHandle>
    {
        public long Id { get; }
        public bool IsValid
        {
            get
            {
                return Id != 0;
            }
        }

        internal AudioPlaybackHandle(long id)
        {
            Id = id;
        }

        public bool Equals(AudioPlaybackHandle other)
        {
            return Id == other.Id;
        }

        public override bool Equals(object obj)
        {
            return obj is AudioPlaybackHandle other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Id.GetHashCode();
        }

        public override string ToString()
        {
            return Id.ToString();
        }
    }
}
