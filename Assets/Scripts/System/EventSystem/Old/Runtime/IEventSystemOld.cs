using global::System;

namespace Peter28.System.EventSystem
{
    public interface IEventSystemOld
    {
        EventSubscription Subscribe<TEvent>(Action<TEvent> handler);
        void Publish<TEvent>(TEvent eventData);
    }
}
