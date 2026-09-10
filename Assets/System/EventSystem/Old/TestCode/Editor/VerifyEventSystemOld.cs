using global::System;
using global::System.Collections.Generic;
using global::System.Threading;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.EventSystem
{
    public static class VerifyEventSystemOld
    {
        private static int checks;

        [MenuItem("Tools/Event System/Verify Old Delegate Version")]
        public static void RunFromMenu()
        {
            Debug.Log(Main());
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("FAIL: " + message);
            }

            checks++;
        }

        public static string Main()
        {
            checks = 0;
            int failures = 0;
            using (EventSystemOld events = new EventSystemOld((type, exception) =>
            {
                failures++;
            }))
            {
                IEventSystemOld contract = events;
                contract.Publish(1);
                int total = 0;
                Action<int> handler = value =>
                {
                    total += value;
                };
                EventSubscription first = contract.Subscribe(handler);
                EventSubscription second = contract.Subscribe(handler);
                contract.Publish(2);
                Require(total == 4, "synchronous duplicate subscriptions");
                first.Dispose();
                first.Dispose();
                contract.Publish(2);
                Require(total == 6, "unique delegate removes one subscription");
                second.Dispose();
                contract.Publish(2);
                Require(total == 6, "all subscriptions disposed");
                contract.Subscribe<object>(value =>
                {
                    throw new Exception("Wrong type delivery");
                });
                contract.Publish("exact type only");
                Require(failures == 0, "exact type matching");
                contract.Subscribe<int>(value =>
                {
                    throw new InvalidOperationException("Expected test exception");
                });
                contract.Subscribe<int>(value =>
                {
                    total += value;
                });
                contract.Publish(1);
                Require(failures == 1 && total == 7, "exception isolation");
                int health = 0;
                contract.Subscribe<HealthChangedEvent>(message =>
                {
                    health = message.CurrentHealth;
                });
                contract.Publish(new HealthChangedEvent(100, 80));
                Require(health == 80, "readonly struct event");
                bool threadRejected = false;
                Thread worker = new Thread(() =>
                {
                    try
                    {
                        contract.Publish(1);
                    }
                    catch (InvalidOperationException)
                    {
                        threadRejected = true;
                    }
                });
                worker.Start();
                worker.Join();
                Require(threadRejected, "thread guard");
            }

            using (EventSystemOld events = new EventSystemOld())
            {
                List<string> order = new List<string>();
                EventSubscription removed = null;
                events.Subscribe<int>(value =>
                {
                    order.Add("A" + value);
                    if (value == 1)
                    {
                        removed.Dispose();
                        events.Subscribe<int>(nested =>
                        {
                            order.Add("C" + nested);
                        });
                        events.Publish(2);
                    }
                });
                removed = events.Subscribe<int>(value =>
                {
                    order.Add("B" + value);
                });
                events.Publish(1);
                Require(string.Join(",", order) == "A1,A2,C2,B1", "snapshot mutation and immediate nested publication");
            }

            EventSystemOld disposed = new EventSystemOld();
            EventSubscription retained = disposed.Subscribe<int>(value =>
            {
                checks++;
            });
            disposed.Dispose();
            disposed.Dispose();
            retained.Dispose();
            bool rejected = false;
            try
            {
                disposed.Publish(1);
            }
            catch (ObjectDisposedException)
            {
                rejected = true;
            }

            Require(rejected, "disposed system and idempotent token cleanup");
            return "PASS: " + checks + " checks; Old Delegate[] implementation without owner/EventListener.";
        }
    }
}
