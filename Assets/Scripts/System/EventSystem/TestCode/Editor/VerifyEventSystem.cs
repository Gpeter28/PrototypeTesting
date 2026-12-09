using global::System;
using global::System.Collections.Generic;
using global::System.Threading;
using UnityEngine;

namespace Peter28.System.EventSystem
{
    public static class VerifyEventSystem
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

        public static string Main()
        {
            checks = 0;
            checks += VerifyEventOwners.Main();
            int errors = 0;
            using (EventSystem bus = new EventSystem((type, exception) =>
            {
                errors++;
            }))
            {
                bus.Publish(1);
                int sum = 0;
                Action<int> handler = value =>
                {
                    sum += value;
                };
                EventSubscription first = bus.Subscribe(handler);
                EventSubscription second = bus.Subscribe(handler);
                bus.Publish(2);
                Require(sum == 4, "duplicate subscriptions both execute synchronously");
                first.Dispose();
                first.Dispose();
                bus.Publish(2);
                Require(sum == 6, "dispose removes exactly one registration and is idempotent");
                second.Dispose();
                bus.Subscribe<object>(value =>
                {
                    throw new Exception("Wrong type delivered");
                });
                bus.Publish("exact type");
                Require(errors == 0, "no base-type dispatch");

                int tail = 0;
                bus.Subscribe<int>(value =>
                {
                    throw new InvalidOperationException("Expected test exception");
                });
                bus.Subscribe<int>(value =>
                {
                    tail++;
                });
                bus.Publish(1);
                Require(errors == 1 && tail == 1, "exception isolation");
                bool threadRejected = false;
                Thread worker = new Thread(() =>
                {
                    try
                    {
                        bus.Publish(1);
                    }
                    catch (InvalidOperationException)
                    {
                        threadRejected = true;
                    }
                });
                worker.Start();
                worker.Join();
                Require(threadRejected, "wrong thread rejected");
            }

            using (EventSystem bus = new EventSystem())
            {
                List<string> order = new List<string>();
                EventSubscription removed = null;
                EventSubscription added = null;
                bus.Subscribe<int>(value =>
                {
                    order.Add("A" + value);
                    if (value == 1)
                    {
                        removed.Dispose();
                        added = bus.Subscribe<int>(nested =>
                        {
                            order.Add("C" + nested);
                        });
                        bus.Publish(2);
                    }
                });
                removed = bus.Subscribe<int>(value =>
                {
                    order.Add("B" + value);
                });
                bus.Publish(1);
                Require(string.Join(",", order) == "A1,A2,C2,B1", "snapshot mutations and immediate nested publication");
                added.Dispose();
            }

            EventSystem disposed = new EventSystem();
            EventSubscription retained = disposed.Subscribe<int>(value =>
            {
                Debug.Log(value);
            });
            disposed.Dispose();
            retained.Dispose();
            disposed.Dispose();
            bool rejected = false;
            try
            {
                disposed.Publish(1);
            }
            catch (ObjectDisposedException)
            {
                rejected = true;
            }

            Require(rejected, "disposed bus rejects publication; handles remain safely disposable");
            Require(UnityEditor.EditorApplication.isPlaying, "live Play mode");
            EventSystemDemo demo = UnityEngine.Object.FindAnyObjectByType<EventSystemDemo>();
            Require(demo != null, "demo loaded");
            demo.Damage.Heal(100);
            using (demo.Events.Subscribe<DamageAppliedEvent>(message =>
            {
                demo.Damage.Heal(5);
            }))
            {
                demo.Damage.ApplyDamage(20);
                Require(demo.Damage.Health == 85 && demo.Hud.DisplayedHealth == 85, "nested heal cannot restore a stale HUD value");
            }
            demo.Damage.Heal(100);
            demo.Damage.ApplyDamage(15);
            Require(demo.Damage.Health == 85 && demo.Hud.DisplayedHealth == 85, "damage updates state and HUD");
            demo.ToggleHud();
            int notifications = demo.Hud.Notifications;
            demo.Damage.ApplyDamage(15);
            demo.TogglePanel();
            Require(demo.Hud.DisplayedHealth == 85 && demo.Hud.Notifications == notifications, "disabled HUD unsubscribed");
            demo.ToggleHud();
            Require(demo.Hud.DisplayedHealth == 70 && demo.Hud.DisplayedPanelOpen == demo.PanelOpen, "reenable reads current state");
            demo.Damage.Heal(10);
            Require(demo.Hud.DisplayedHealth == 80 && demo.Hud.Notifications == notifications + 1, "reenable has no duplicate listeners");
            demo.Damage.ApplyDamage(int.MaxValue);
            Require(demo.Damage.Health == 0 && demo.Hud.DisplayedHealth == 0, "overkill clamps health");
            int damageCount = demo.DamageNotifications;
            demo.Damage.ApplyDamage(15);
            Require(demo.DamageNotifications == damageCount, "dead target produces no further damage");
            demo.Damage.Heal(int.MaxValue);
            Require(demo.Damage.Health == 100, "healing caps without integer overflow");
            if (demo.PanelOpen)
            {
                demo.TogglePanel();
            }

            return "PASS: " + checks + " checks; event bus contracts and live damage/UI integration.";
        }
    }
}
