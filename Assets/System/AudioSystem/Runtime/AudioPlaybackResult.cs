namespace Peter28.System.AudioSystem
{
    public readonly struct AudioPlaybackResult
    {
        public AudioPlaybackHandle Handle { get; }
        public string EventId { get; }
        public AudioEndReason Reason { get; }
        public string Error { get; }

        internal AudioPlaybackResult(AudioPlaybackHandle handle, string eventId, AudioEndReason reason, string error)
        {
            Handle = handle;
            EventId = eventId;
            Reason = reason;
            Error = error;
        }
    }
}
