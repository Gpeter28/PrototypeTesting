using global::System;

namespace Peter28.System.AudioSystem
{
    internal sealed class AudioPlaybackEntry
    {
        public AudioPlaybackHandle Handle;
        public string EventId;
        public AudioPlayOptions Options;
        public AudioResourceEntry Resource;
        public AudioVoice Voice;
        public AudioPlaybackState State;
        public AudioEndReason StopReason;
        public bool HasOwner;
        public bool HasFollow;
        public bool WantsPause;
        public float SeekSeconds;
        public float CreatedAt;
        public Action<AudioPlaybackResult> Callback;
    }
}
