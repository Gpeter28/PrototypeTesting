using global::System;
using global::System.Collections.Generic;
using global::System.Threading;
using UnityEngine;

namespace Peter28.System.EventSystem
{
    /// <summary>Instance-based synchronous events, identified by case-sensitive strings.</summary>
    public sealed class EventSystemDeparted : IEventSystemDeparted, IDisposable
    {
        private readonly Dictionary<string, EventRouteDeparted> routes = new Dictionary<string, EventRouteDeparted>(StringComparer.Ordinal);
        private readonly int ownerThreadId = Thread.CurrentThread.ManagedThreadId;
        private readonly Action<string, Exception> exceptionHandler;
        private long nextListenerId;
        private bool disposed;

        public EventSystemDeparted(Action<string, Exception> exceptionHandler = null)
        {
            this.exceptionHandler = exceptionHandler ?? LogException;
        }

        public EventSubscription Register(string eventId, Action handler, object owner = null)
        {
            return RegisterInternal(eventId, handler, owner);
        }

        public void Send(string eventId)
        {
            Dispatch<Action, bool>(eventId, false, (callback, values) =>
            {
                callback();
            });
        }

        public EventSubscription Register<TArgs>(string eventId, Action<TArgs> handler, object owner = null)
        {
            return RegisterInternal(eventId, handler, owner);
        }

        public void Send<TArgs>(string eventId, TArgs arg1)
        {
            Dispatch<Action<TArgs>, TArgs>(eventId, arg1, (callback, values) =>
            {
                callback(values);
            });
        }

        public EventSubscription Register<T1, T2>(string eventId, Action<T1, T2> handler, object owner = null)
        {
            return RegisterInternal(eventId, handler, owner);
        }

        public void Send<T1, T2>(string eventId, T1 arg1, T2 arg2)
        {
            Dispatch<Action<T1, T2>, (T1, T2)>(eventId, (arg1, arg2), (callback, values) =>
            {
                callback(values.Item1, values.Item2);
            });
        }

        public EventSubscription Register<T1, T2, T3>(string eventId, Action<T1, T2, T3> handler, object owner = null)
        {
            return RegisterInternal(eventId, handler, owner);
        }

        public void Send<T1, T2, T3>(string eventId, T1 arg1, T2 arg2, T3 arg3)
        {
            Dispatch<Action<T1, T2, T3>, (T1, T2, T3)>(eventId, (arg1, arg2, arg3), (callback, values) =>
            {
                callback(values.Item1, values.Item2, values.Item3);
            });
        }

        public void Unregister(string eventId, object owner)
        {
            EnsureOwnerThread();
            ValidateId(eventId);
            ValidateOwner(owner);
            if (disposed)
            {
                return;
            }

            if (routes.TryGetValue(eventId, out EventRouteDeparted route))
            {
                RemoveOwner(route, owner);
            }
        }

        public void UnregisterAll(object owner)
        {
            EnsureOwnerThread();
            ValidateOwner(owner);
            if (disposed)
            {
                return;
            }

            foreach (EventRouteDeparted route in routes.Values)
            {
                RemoveOwner(route, owner);
            }
        }

        public void Dispose()
        {
            EnsureOwnerThread();
            routes.Clear();
            disposed = true;
        }

        private EventSubscription RegisterInternal<TCallback>(string eventId, TCallback handler, object owner)
            where TCallback : Delegate
        {
            EnsureUsable();
            ValidateId(eventId);
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            if (!routes.TryGetValue(eventId, out EventRouteDeparted route))
            {
                route = new EventRouteDeparted(typeof(TCallback));
                routes.Add(eventId, route);
            }

            ValidateSignature(eventId, route, typeof(TCallback));
            long listenerId = ++nextListenerId;
            EventListenerDeparted[] next = new EventListenerDeparted[route.Listeners.Length + 1];
            Array.Copy(route.Listeners, next, route.Listeners.Length);
            next[next.Length - 1] = new EventListenerDeparted(listenerId, handler, owner);
            route.Listeners = next;
            return new EventSubscription(() =>
            {
                RemoveListener(eventId, listenerId);
            });
        }

        private void Dispatch<TCallback, TArgs>(string eventId, TArgs args, Action<TCallback, TArgs> invoke)
            where TCallback : Delegate
        {
            EnsureUsable();
            ValidateId(eventId);
            if (!routes.TryGetValue(eventId, out EventRouteDeparted route))
            {
                return;
            }

            ValidateSignature(eventId, route, typeof(TCallback));
            EventListenerDeparted[] snapshot = route.Listeners;
            foreach (EventListenerDeparted listener in snapshot)
            {
                try
                {
                    invoke((TCallback)listener.Callback, args);
                }
                catch (Exception exception)
                {
                    try
                    {
                        exceptionHandler(eventId, exception);
                    }
                    catch (Exception reportingException)
                    {
                        LogException(eventId, exception);
                        Debug.LogException(reportingException);
                    }
                }
            }
        }

        private void RemoveListener(string eventId, long listenerId)
        {
            EnsureOwnerThread();
            if (disposed || !routes.TryGetValue(eventId, out EventRouteDeparted route))
            {
                return;
            }

            EventListenerDeparted[] previous = route.Listeners;
            for (int index = 0; index < previous.Length; index++)
            {
                if (previous[index].Id == listenerId)
                {
                    EventListenerDeparted[] next = new EventListenerDeparted[previous.Length - 1];
                    Array.Copy(previous, 0, next, 0, index);
                    Array.Copy(previous, index + 1, next, index, previous.Length - index - 1);
                    route.Listeners = next;
                    return;
                }
            }
        }

        private static void RemoveOwner(EventRouteDeparted route, object owner)
        {
            int remaining = 0;
            foreach (EventListenerDeparted listener in route.Listeners)
            {
                if (!ReferenceEquals(listener.Owner, owner))
                {
                    remaining++;
                }
            }

            if (remaining == route.Listeners.Length)
            {
                return;
            }

            EventListenerDeparted[] next = new EventListenerDeparted[remaining];
            int index = 0;
            foreach (EventListenerDeparted listener in route.Listeners)
            {
                if (!ReferenceEquals(listener.Owner, owner))
                {
                    next[index++] = listener;
                }
            }

            route.Listeners = next;
        }

        private static void ValidateSignature(string eventId, EventRouteDeparted route, Type signature)
        {
            if (route.Signature != signature)
            {
                throw new InvalidOperationException("Event '" + eventId + "' expects " + route.Signature + ", received " + signature + ".");
            }
        }

        private static void ValidateId(string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId))
            {
                throw new ArgumentException("Event ID must not be empty.", nameof(eventId));
            }
        }

        private static void ValidateOwner(object owner)
        {
            // Use identity semantics, including Unity objects whose native object was destroyed.
            if (ReferenceEquals(owner, null))
            {
                throw new ArgumentNullException(nameof(owner));
            }
        }

        private void EnsureUsable()
        {
            EnsureOwnerThread();
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(EventSystemDeparted));
            }
        }

        private void EnsureOwnerThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != ownerThreadId)
            {
                throw new InvalidOperationException("Create and use EventSystemDeparted on the Unity main thread.");
            }
        }

        private static void LogException(string eventId, Exception exception)
        {
            Debug.LogError("Event listener failed: " + eventId);
            Debug.LogException(exception);
        }
    }
}
