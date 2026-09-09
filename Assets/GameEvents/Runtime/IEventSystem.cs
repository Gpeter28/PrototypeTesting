using System;

namespace GameEvents
{
    public interface IEventSystem
    {
        EventSubscription Subscribe<TEvent>(Action<TEvent> handler);
        void Publish<TEvent>(TEvent eventData);
    }
}
