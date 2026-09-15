using global::System;

namespace Peter28.System.EventSystem
{
    internal sealed class EventRouteDeparted
    {
        public Type Signature { get; }
        public EventListenerDeparted[] Listeners { get; set; } = Array.Empty<EventListenerDeparted>();

        public EventRouteDeparted(Type signature)
        {
            Signature = signature;
        }
    }
}
