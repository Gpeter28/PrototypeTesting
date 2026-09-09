namespace GameEvents.Demo
{
    public readonly struct PanelStateChangedEvent
    {
        public bool IsOpen { get; }

        public PanelStateChangedEvent(bool isOpen)
        {
            IsOpen = isOpen;
        }
    }
}
