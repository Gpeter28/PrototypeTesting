using global::System;
using global::System.Collections.Generic;

namespace Peter28.System.EventSystem
{
    public static class VerifyEventOwners
    {
        private static int checks;

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("FAIL: " + message);
            }

            checks++;
        }

        public static int Main()
        {
            checks = 0;
            object owner = new object();
            object otherOwner = new object();
            EventSystem events = new EventSystem();
            IEventSystem contract = events;
            int owned = 0;
            int other = 0;
            int unowned = 0;
            int explicitNull = 0;
            int text = 0;
            Action<int> callback = value =>
            {
                owned += value;
            };
            EventSubscription first = contract.Subscribe(callback, owner);
            EventSubscription second = contract.Subscribe(callback, owner);
            EventSubscription anonymous = contract.Subscribe<int>(value =>
            {
                unowned += value;
            });
            EventSubscription nullOwner = contract.Subscribe<int>(value =>
            {
                explicitNull += value;
            }, null);
            contract.Subscribe<int>(value =>
            {
                other += value;
            }, otherOwner);
            contract.Subscribe<string>(value =>
            {
                text++;
            }, owner);
            contract.Publish(1);
            Require(owned == 2 && other == 1 && unowned == 1 && explicitNull == 1, "owner optional and duplicate registrations independent");
            first.Dispose();
            first.Dispose();
            contract.Publish(1);
            Require(owned == 3, "single handle cancels only one owned registration");
            contract.Unregister<int>(owner);
            contract.Publish(1);
            contract.Publish("still registered");
            Require(owned == 3 && text == 1 && other == 3, "typed owner removal preserves other event types and owners");
            contract.Subscribe(callback, owner);
            contract.Subscribe(callback, owner);
            contract.UnregisterAll(owner);
            contract.UnregisterAll(owner);
            second.Dispose();
            contract.Publish(1);
            contract.Publish("removed");
            Require(owned == 3 && text == 1 && other == 4, "bulk owner removal covers all types and duplicates");
            Require(unowned == 4 && explicitNull == 4, "unowned listeners untouched by owner cleanup");
            bool rejectedNull = false;
            try
            {
                contract.UnregisterAll(null);
            }
            catch (ArgumentNullException)
            {
                rejectedNull = true;
            }

            Require(rejectedNull, "null owner cleanup rejected to protect ungrouped listeners");
            anonymous.Dispose();
            nullOwner.Dispose();
            contract.Publish(1);
            Require(unowned == 4 && explicitNull == 4, "null-owner registrations released by handles");
            events.Dispose();
            contract.UnregisterAll(owner);
            contract.Unregister<int>(owner);
            first.Dispose();
            Require(true, "owner cleanup remains safe after system disposal");

            using (EventSystem nested = new EventSystem())
            {
                List<string> order = new List<string>();
                nested.Subscribe<int>(value =>
                {
                    order.Add("A" + value);
                    if (value == 1)
                    {
                        nested.UnregisterAll(owner);
                        nested.Subscribe<int>(next =>
                        {
                            order.Add("C" + next);
                        }, owner);
                        nested.Publish(2);
                    }
                });
                nested.Subscribe<int>(value =>
                {
                    order.Add("B" + value);
                }, owner);
                nested.Publish(1);
                Require(string.Join(",", order) == "A1,A2,C2,B1", "snapshot and immediate nested publish during owner cleanup");
            }

            return checks;
        }
    }
}
