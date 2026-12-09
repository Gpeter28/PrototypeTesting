namespace Peter28.System.AudioSystem
{
    public readonly struct AudioResourceSnapshot
    {
        public string EventId { get; }
        public int References { get; }
        public bool Loading { get; }
        public bool Ready { get; }
        public string Error { get; }

        internal AudioResourceSnapshot(string eventId, int references, bool loading, bool ready, string error)
        {
            EventId = eventId;
            References = references;
            Loading = loading;
            Ready = ready;
            Error = error;
        }
    }
}
