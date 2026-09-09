using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace GameEvents
{
    /// <summary>Create and use on the Unity main thread. Subscription arrays are copy-on-write.</summary>
    public sealed class EventSystem : IEventSystem, IDisposable
    {
        private readonly Dictionary<Type, Delegate[]> handlers = new Dictionary<Type, Delegate[]>();
        private readonly int ownerThreadId = Thread.CurrentThread.ManagedThreadId;
        private readonly Action<Type, Exception> exceptionHandler;
        private bool disposed;

        public EventSystem(Action<Type, Exception> exceptionHandler = null)
        {
            this.exceptionHandler = exceptionHandler ?? LogException;
        }

        public EventSubscription Subscribe<TEvent>(Action<TEvent> handler)
        {
            EnsureUsable();
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            // A unique wrapper makes duplicate registrations independently disposable.
            Action<TEvent> registration = eventData =>
            {
                handler(eventData);
            };
            Type eventType = typeof(TEvent);
            handlers.TryGetValue(eventType, out Delegate[] previous);
            int count = previous == null ? 0 : previous.Length;
            Delegate[] next = new Delegate[count + 1];
            if (count > 0)
            {
                Array.Copy(previous, next, count);
            }

            next[count] = registration;
            handlers[eventType] = next;
            return new EventSubscription(() =>
            {
                Unsubscribe(eventType, registration);
            });
        }

        public void Publish<TEvent>(TEvent eventData)
        {
            EnsureUsable();
            if (!handlers.TryGetValue(typeof(TEvent), out Delegate[] snapshot))
            {
                return;
            }

            // Snapshot remains valid when callbacks change subscriptions or publish recursively.
            foreach (Delegate handler in snapshot)
            {
                try
                {
                    ((Action<TEvent>)handler)(eventData);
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

        public void Dispose()
        {
            EnsureOwnerThread();
            handlers.Clear();
            disposed = true;
        }

        private void Unsubscribe(Type eventType, Delegate registration)
        {
            EnsureOwnerThread();
            if (disposed || !handlers.TryGetValue(eventType, out Delegate[] previous))
            {
                return;
            }

            int index = Array.FindIndex(previous, item =>
            {
                return ReferenceEquals(item, registration);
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

            Delegate[] next = new Delegate[previous.Length - 1];
            Array.Copy(previous, 0, next, 0, index);
            Array.Copy(previous, index + 1, next, index, previous.Length - index - 1);
            handlers[eventType] = next;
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
