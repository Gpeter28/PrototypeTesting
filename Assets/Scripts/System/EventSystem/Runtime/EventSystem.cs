using global::System;
using global::System.Collections.Generic;
using global::System.Threading;
using UnityEngine;

namespace Peter28.System.EventSystem
{
    /// <summary>Create and use on the Unity main thread. Subscription arrays are copy-on-write.</summary>
    public sealed class EventSystem : IEventSystem, IDisposable
    {
        private readonly Dictionary<Type, EventListener[]> handlers = new Dictionary<Type, EventListener[]>();
        private readonly int ownerThreadId = Thread.CurrentThread.ManagedThreadId;
        private readonly Action<Type, Exception> exceptionHandler;
        private bool disposed;
        private long nextListenerId;

        public EventSystem(Action<Type, Exception> exceptionHandler = null)
        {
            this.exceptionHandler = exceptionHandler ?? LogException;
        }

        public EventSubscription Subscribe<TEvent>(Action<TEvent> handler, object owner = null)
        {
            EnsureUsable();
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            long listenerId = ++nextListenerId;
            Type eventType = typeof(TEvent);
            handlers.TryGetValue(eventType, out EventListener[] previous);
            int count = previous == null ? 0 : previous.Length;
            EventListener[] next = new EventListener[count + 1];
            if (count > 0)
            {
                Array.Copy(previous, next, count);
            }

            next[count] = new EventListener(listenerId, handler, owner);
            handlers[eventType] = next;
            return new EventSubscription(() =>
            {
                Unsubscribe(eventType, listenerId);
            });
        }

        public void Publish<TEvent>(TEvent eventData)
        {
            EnsureUsable();
            if (!handlers.TryGetValue(typeof(TEvent), out EventListener[] snapshot))
            {
                return;
            }

            // Snapshot remains valid when callbacks change subscriptions or publish recursively.
            foreach (EventListener listener in snapshot)
            {
                try
                {
                    ((Action<TEvent>)listener.Callback)(eventData);
                }
                catch (Exception exception)
                {
                    try
                    {
                        exceptionHandler(typeof(TEvent), exception);
                    }
                    catch (Exception reportingException)
                    {
                        LogException(typeof(TEvent), exception);
                        Debug.LogException(reportingException);
                    }
                }
            }
        }

        /// <summary>Remove all subscriptions for this owner and this exact event type.</summary>
        public void Unregister<TEvent>(object owner)
        {
            EnsureOwnerThread();
            ValidateOwner(owner);
            if (!disposed)
            {
                RemoveOwner(typeof(TEvent), owner);
            }
        }

        /// <summary>Null-owner subscriptions are ungrouped and must be released by their handles.</summary>
        public void UnregisterAll(object owner)
        {
            EnsureOwnerThread();
            ValidateOwner(owner);
            if (disposed)
            {
                return;
            }

            Type[] eventTypes = new Type[handlers.Count];
            handlers.Keys.CopyTo(eventTypes, 0);
            foreach (Type eventType in eventTypes)
            {
                RemoveOwner(eventType, owner);
            }
        }

        public void Dispose()
        {
            EnsureOwnerThread();
            handlers.Clear();
            disposed = true;
        }

        private void Unsubscribe(Type eventType, long listenerId)
        {
            EnsureOwnerThread();
            if (disposed || !handlers.TryGetValue(eventType, out EventListener[] previous))
            {
                return;
            }

            int index = Array.FindIndex(previous, item =>
            {
                return item.Id == listenerId;
            });
            if (index < 0)
            {
                return;
            }

            if (previous.Length == 1)
            {
                handlers.Remove(eventType);
                return;
            }

            EventListener[] next = new EventListener[previous.Length - 1];
            Array.Copy(previous, 0, next, 0, index);
            Array.Copy(previous, index + 1, next, index, previous.Length - index - 1);
            handlers[eventType] = next;
        }

        private void RemoveOwner(Type eventType, object owner)
        {
            if (!handlers.TryGetValue(eventType, out EventListener[] previous))
            {
                return;
            }

            int remaining = 0;
            foreach (EventListener listener in previous)
            {
                if (!ReferenceEquals(listener.Owner, owner))
                {
                    remaining++;
                }
            }

            if (remaining == previous.Length)
            {
                return;
            }

            if (remaining == 0)
            {
                handlers.Remove(eventType);
                return;
            }

            EventListener[] next = new EventListener[remaining];
            int index = 0;
            foreach (EventListener listener in previous)
            {
                if (!ReferenceEquals(listener.Owner, owner))
                {
                    next[index++] = listener;
                }
            }

            handlers[eventType] = next;
        }

        private static void ValidateOwner(object owner)
        {
            if (ReferenceEquals(owner, null))
            {
                throw new ArgumentNullException(nameof(owner), "Pass a non-null owner, or dispose the individual subscription handle.");
            }
        }

        private void EnsureUsable()
        {
            EnsureOwnerThread();
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(EventSystem));
            }
        }

        private void EnsureOwnerThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != ownerThreadId)
            {
                throw new InvalidOperationException("EventSystem must be used on its owning Unity main thread.");
            }
        }

        private static void LogException(Type eventType, Exception exception)
        {
            Debug.LogError("Event listener failed: " + eventType.FullName);
            Debug.LogException(exception);
        }
    }
}
