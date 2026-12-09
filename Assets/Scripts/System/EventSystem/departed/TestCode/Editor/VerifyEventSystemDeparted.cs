using global::System;
using global::System.Collections.Generic;
using global::System.Threading;
using UnityEngine;

namespace Peter28.System.EventSystem
{
    public static class VerifyEventSystemDeparted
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

        private static void MustThrow<TException>(Action action, string message)
            where TException : Exception
        {
            bool thrown = false;
            try
            {
                action();
            }
            catch (TException)
            {
                thrown = true;
            }

            Require(thrown, message);
        }

        public static string Main()
        {
            checks = 0;
            int failures = 0;
            using (EventSystemDeparted events = new EventSystemDeparted((id, exception) =>
            {
                failures++;
            }))
            {
                events.Send("unknown", 1);
                int zero = 0;
                int health = 0;
                int gold = 0;
                string pair = null;
                string triple = null;
                events.Register("zero", () =>
                {
                    zero++;
                });
                events.Register<int>("health", value =>
                {
                    health = value;
                });
                events.Register<int>("gold", value =>
                {
                    gold = value;
                });
                events.Register<int, string>("pair", (count, name) =>
                {
                    pair = count + name;
                });
                events.Register<int, bool, string>("triple", (count, flag, name) =>
                {
                    triple = count + ":" + flag + ":" + name;
                });
                events.Send("zero");
                events.Send("health", 80);
                events.Send("gold", 7);
                events.Send("pair", 2, "items");
                events.Send("triple", 3, true, "ok");
                Require(zero == 1, "zero arguments");
                Require(health == 80 && gold == 7, "same argument type, distinct IDs");
                Require(pair == "2items", "two arguments");
                Require(triple == "3:True:ok", "three arguments");
                events.Send("Health", 99);
                Require(health == 80, "case-sensitive IDs");
                events.Register<string>("nullable", value =>
                {
                    pair = value;
                });
                events.Send<string>("nullable", null);
                Require(pair == null, "null reference argument");
                MustThrow<InvalidOperationException>(() =>
                {
                    events.Send("health", "wrong");
                }, "send rejects wrong type");
                MustThrow<InvalidOperationException>(() =>
                {
                    events.Send("health");
                }, "send rejects wrong arity");
                MustThrow<InvalidOperationException>(() =>
                {
                    events.Register<float>("health", value =>
                    {
                        gold++;
                    });
                }, "register rejects conflicting signature");
                MustThrow<ArgumentException>(() =>
                {
                    events.Send(" ");
                }, "empty ID rejected");
                MustThrow<ArgumentNullException>(() =>
                {
                    events.Register<int>("null_handler", null);
                }, "null handler rejected");

                object owner = new object();
                object otherOwner = new object();
                int owned = 0;
                int other = 0;
                Action<int> callback = value =>
                {
                    owned += value;
                };
                EventSubscription first = events.Register("owned", callback, owner);
                EventSubscription second = events.Register("owned", callback, owner);
                events.Register<int>("owned", value =>
                {
                    other += value;
                }, otherOwner);
                events.Register("other_id", callback, owner);
                events.Send("owned", 1);
                Require(owned == 2 && other == 1, "duplicate owner registrations tracked");
                first.Dispose();
                first.Dispose();
                events.Send("owned", 1);
                Require(owned == 3 && other == 2, "token removes exactly one registration");
                events.Unregister("owned", owner);
                events.Send("owned", 1);
                events.Send("other_id", 1);
                Require(owned == 4 && other == 3, "owner removal scoped to one event");
                events.Register("owned", callback, owner);
                events.Register("owned", callback, owner);
                events.UnregisterAll(owner);
                events.UnregisterAll(owner);
                second.Dispose();
                events.Send("owned", 1);
                events.Send("other_id", 1);
                Require(owned == 4 && other == 4, "bulk removal covers duplicate and multiple IDs");
                MustThrow<InvalidOperationException>(() =>
                {
                    events.Send("other_id", "wrong");
                }, "signature retained after all subscribers removed");
                events.Register<int>("errors", value =>
                {
                    throw new InvalidOperationException("Expected test failure");
                });
                events.Register<int>("errors", value =>
                {
                    gold = value;
                });
                events.Send("errors", 10);
                Require(failures == 1 && gold == 10, "listener exceptions isolated");
                bool rejected = false;
                Thread worker = new Thread(() =>
                {
                    try
                    {
                        events.Send("zero");
                    }
                    catch (InvalidOperationException)
                    {
                        rejected = true;
                    }
                });
                worker.Start();
                worker.Join();
                Require(rejected, "worker thread rejected");
            }

            using (EventSystemDeparted events = new EventSystemDeparted())
            {
                List<string> order = new List<string>();
                object owner = new object();
                events.Register<int>("nested", value =>
                {
                    order.Add("A" + value);
                    if (value == 1)
                    {
                        events.UnregisterAll(owner);
                        events.Register<int>("nested", nested =>
                        {
                            order.Add("C" + nested);
                        });
                        events.Send("nested", 2);
                    }
                });
                events.Register<int>("nested", value =>
                {
                    order.Add("B" + value);
                }, owner);
                events.Send("nested", 1);
                Require(string.Join(",", order) == "A1,A2,C2,B1", "snapshot survives bulk removal and nested send");
            }

            EventSystemDeparted disposed = new EventSystemDeparted();
            object retainedOwner = new object();
            EventSubscription retained = disposed.Register("event", () =>
            {
                checks++;
            }, retainedOwner);
            disposed.Dispose();
            retained.Dispose();
            disposed.UnregisterAll(retainedOwner);
            disposed.Dispose();
            MustThrow<ObjectDisposedException>(() =>
            {
                disposed.Send("event");
            }, "disposed system rejects send");
            MustThrow<ObjectDisposedException>(() =>
            {
                disposed.Register("event", () =>
                {
                    checks++;
                });
            }, "disposed system rejects registration");

            Require(UnityEditor.EditorApplication.isPlaying, "Play mode active");
            EventSystemDemoDeparted demo = UnityEngine.Object.FindAnyObjectByType<EventSystemDemoDeparted>();
            Require(demo != null && demo.Damage != null, "new demo initialized");
            demo.Damage.Heal(100);
            using (demo.Events.Register<int, int>(EventIdDeparted.DamageApplied, (amount, remaining) =>
            {
                demo.Damage.Heal(5);
            }))
            {
                demo.Damage.ApplyDamage(20);
                Require(demo.Damage.Health == 85 && demo.Hud.DisplayedHealth == 85, "nested heal cannot restore a stale HUD value");
            }
            demo.Damage.Heal(100);
            demo.Damage.ApplyDamage(15);
            Require(demo.Damage.Health == 85 && demo.Hud.DisplayedHealth == 85, "damage and HUD");
            demo.ToggleHud();
            int notifications = demo.Hud.Notifications;
            demo.Damage.ApplyDamage(15);
            demo.TogglePanel();
            Require(demo.Hud.DisplayedHealth == 85 && demo.Hud.Notifications == notifications, "disabled HUD bulk-unsubscribed");
            demo.ToggleHud();
            Require(demo.Hud.DisplayedHealth == 70 && demo.Hud.DisplayedPanelOpen == demo.PanelOpen, "HUD resynchronizes state");
            demo.Damage.Heal(10);
            Require(demo.Hud.DisplayedHealth == 80 && demo.Hud.Notifications == notifications + 1, "no duplicated UI notifications");
            demo.Damage.ApplyDamage(int.MaxValue);
            Require(demo.Damage.Health == 0 && demo.Hud.DisplayedHealth == 0, "overkill clamps");
            int damageCount = demo.DamageNotifications;
            demo.Damage.ApplyDamage(15);
            Require(demo.DamageNotifications == damageCount, "dead target ignored");
            demo.Damage.Heal(int.MaxValue);
            Require(demo.Damage.Health == 100, "healing capped");
            if (demo.PanelOpen)
            {
                demo.TogglePanel();
            }

            return "PASS: " + checks + " checks; ID + direct parameters + owner cleanup + live demo.";
        }
    }
}
