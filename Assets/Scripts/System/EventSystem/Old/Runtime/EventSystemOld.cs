using global::System;
using global::System.Collections.Generic;
using global::System.Threading;
using UnityEngine;

namespace Peter28.System.EventSystem
{
    /// <summary>Minimal type-based version: delegate snapshots, no owner or EventListener.</summary>
    public sealed class EventSystemOld : IEventSystemOld, IDisposable
    {
        private readonly Dictionary<Type, Delegate[]> handlers = new Dictionary<Type, Delegate[]>();
        private readonly int ownerThreadId = Thread.CurrentThread.ManagedThreadId;
        private readonly Action<Type, Exception> exceptionHandler;
        private bool disposed;

        public EventSystemOld(Action<Type, Exception> exceptionHandler = null)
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

            // Each registration gets its own delegate instance, even for duplicate handlers.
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

            foreach (Delegate callback in snapshot)
            {
                try
                {
                    ((Action<TEvent>)callback)(eventData);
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
                throw new ObjectDisposedException(nameof(EventSystemOld));
            }
        }

        private void EnsureOwnerThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != ownerThreadId)
            {
                throw new InvalidOperationException("Create and use EventSystemOld on the Unity main thread.");
            }
        }

        private static void LogException(Type eventType, Exception exception)
        {
            Debug.LogError("Event listener failed: " + eventType.FullName);
            Debug.LogException(exception);
        }
    }
}
