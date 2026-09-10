using global::System;

namespace Peter28.System.EventSystem
{
    public interface IEventSystem
    {
        EventSubscription Subscribe<TEvent>(Action<TEvent> handler, object owner = null);
        void Publish<TEvent>(TEvent eventData);
        void Unregister<TEvent>(object owner);
        void UnregisterAll(object owner);
    }
}
