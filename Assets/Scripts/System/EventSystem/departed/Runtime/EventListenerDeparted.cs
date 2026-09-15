using global::System;

namespace Peter28.System.EventSystem
{
    internal sealed class EventListenerDeparted
    {
        public long Id { get; }
        public Delegate Callback { get; }
        public object Owner { get; }

        public EventListenerDeparted(long id, Delegate callback, object owner)
        {
            Id = id;
            Callback = callback;
            Owner = owner;
        }
    }
}
