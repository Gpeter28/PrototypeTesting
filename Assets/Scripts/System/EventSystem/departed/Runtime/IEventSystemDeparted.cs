using global::System;

namespace Peter28.System.EventSystem
{
    public interface IEventSystemDeparted
    {
        EventSubscription Register(string eventId, Action handler, object owner = null);
        void Send(string eventId);
        EventSubscription Register<TArgs>(string eventId, Action<TArgs> handler, object owner = null);
        void Send<TArgs>(string eventId, TArgs arg1);
        EventSubscription Register<T1, T2>(string eventId, Action<T1, T2> handler, object owner = null);
        void Send<T1, T2>(string eventId, T1 arg1, T2 arg2);
        EventSubscription Register<T1, T2, T3>(string eventId, Action<T1, T2, T3> handler, object owner = null);
        void Send<T1, T2, T3>(string eventId, T1 arg1, T2 arg2, T3 arg3);
        void Unregister(string eventId, object owner);
        void UnregisterAll(object owner);
    }
}
