namespace Peter28.System.SpaceIncremental
{
    public readonly struct SpaceSessionChangedEvent
    {
        public SpaceSession Session { get; }

        public SpaceSessionChangedEvent(SpaceSession session)
        {
            Session = session;
        }
    }
}
