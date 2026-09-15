using global::System;

namespace Peter28.System.EventSystem
{
    internal sealed class EventListener
    {
        public long Id { get; }
        public Delegate Callback { get; }
        public object Owner { get; }

        public EventListener(long id, Delegate callback, object owner)
        {
            Id = id;
            Callback = callback;
            Owner = owner;
        }
    }
}
