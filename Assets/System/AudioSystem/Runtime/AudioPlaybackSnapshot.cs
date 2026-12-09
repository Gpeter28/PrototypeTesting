namespace Peter28.System.AudioSystem
{
    public readonly struct AudioPlaybackSnapshot
    {
        public AudioPlaybackHandle Handle { get; }
        public string EventId { get; }
        public string DebugName { get; }
        public AudioChannel Channel { get; }
        public AudioPlaybackState State { get; }
        public float Age { get; }

        internal AudioPlaybackSnapshot(AudioPlaybackHandle handle, string eventId, string debugName,
            AudioChannel channel, AudioPlaybackState state, float age)
        {
            Handle = handle;
            EventId = eventId;
            DebugName = debugName;
            Channel = channel;
            State = state;
            Age = age;
        }
    }
}
