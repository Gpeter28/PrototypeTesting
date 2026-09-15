using global::System;
using global::System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

namespace Peter28.System.BuffSystem
{
    public static class VerifyBuffSystem
    {
        private static readonly List<UnityEngine.Object> temporary = new List<UnityEngine.Object>();
        private static int checks;

        [MenuItem("Tools/Peter28/Buff System/Verify")]
        public static void Run()
        {
            Debug.Log(Main());
        }

        public static string Main()
        {
            checks = 0;
            try
            {
                var settings = Keep(BuffTestAssets.Make<BuffDemoSettings>("{\"MaximumHealth\":1000,\"BaseAttack\":100}"));
                var dot = Keep(BuffTestAssets.Make<DotDamageEffectDefinition>("{\"interval\":1,\"damage\":10}"));
                var attribute = Keep(BuffTestAssets.Make<AttributeModifierEffectDefinition>("{\"attribute\":\"Attack\",\"percent\":0.2}"));
                var area = Keep(BuffTestAssets.Make<PeriodicAreaDamageEffectDefinition>("{\"interval\":1,\"damage\":10,\"radius\":3}"));
                BuffDefinition poison = Keep(BuffTestAssets.Definition("Poison", new BuffEffectDefinition[]
                {
                    dot
                }));
                BuffDefinition attack = Keep(BuffTestAssets.Definition("Attack", new BuffEffectDefinition[]
                {
                    attribute
                }));
                BuffDefinition flame = Keep(BuffTestAssets.Definition("Flame", new BuffEffectDefinition[]
                {
                    attribute, area
                }));
                BuffDemoActor actor = Actor(settings, 0, new Vector3(5000f, 0f, 0f));
                BuffComponent buffs = actor.GetComponent<BuffComponent>();
                BuffSource a = new BuffSource(101);
                BuffSource b = new BuffSource(202);

                string original = EditorJsonUtility.ToJson(poison);
                BuffInstance first = buffs.Apply(poison, a);
                buffs.Advance(5d);
                Require(actor.Hits == 5 && actor.Health == 950f && !first.IsActive, "single DOT, inclusive expiry");
                Require(buffs.GetInstances().Length == 0, "expired instance removed");

                actor.ResetActor();
                buffs.Apply(poison, a);
                buffs.Advance(3.2d);
                Require(actor.Hits == 3 && actor.Health == 970f, "catch up across multiple ticks");
                buffs.Advance(1.8d);
                Require(actor.Hits == 5, "no damage past expiry");

                actor.ResetActor();
                BuffInstance stacked = buffs.Apply(poison, a);
                buffs.Apply(poison, a);
                buffs.Apply(poison, a);
                buffs.Apply(poison, a);
                buffs.Apply(poison, b);
                Require(stacked.StackCount == 3 && buffs.GetInstances().Length == 2, "stack limit and source separation");
                buffs.Advance(1d);
                Require(actor.Health == 960f && actor.Hits == 2 && actor.LastSourceId == 202, "damage scales and preserves source");
                buffs.RemoveBySource(101);
                buffs.Advance(1d);
                Require(actor.Health == 950f && buffs.GetInstances().Length == 1, "source-specific removal");

                actor.ResetActor();
                BuffInstance refreshed = buffs.Apply(poison, a);
                buffs.Advance(4d);
                buffs.Apply(poison, a);
                Require(Math.Abs(refreshed.RemainingTime - 5d) < 0.000001d, "refresh from current time");
                buffs.Advance(1d);
                Require(actor.Hits == 5 && actor.Health == 940f, "refresh keeps periodic phase");
                buffs.Advance(4d);
                Require(!refreshed.IsActive && actor.Hits == 9 && actor.Health == 860f, "refreshed end includes final tick");

                actor.ResetActor();
                buffs.Apply(attack, a);
                buffs.Apply(attack, a);
                buffs.Apply(attack, b);
                Require(Mathf.Approximately(actor.Attack, 160f), "attribute contributions stack across sources");
                buffs.RemoveBySource(101);
                Require(Mathf.Approximately(actor.Attack, 120f), "remove only source A modifier");
                buffs.Clear();
                Require(Mathf.Approximately(actor.Attack, 100f), "attribute cleanup");

                BuffDefinition independent = Keep(BuffTestAssets.Definition("Independent", new BuffEffectDefinition[]
                {
                    dot
                },
                    BuffStackMode.Independent, BuffOverflowMode.ReplaceEarliest, 2));
                actor.ResetActor();
                BuffInstance old = buffs.Apply(independent, a);
                buffs.Advance(1d);
                buffs.Apply(independent, a);
                buffs.Advance(1d);
                buffs.Apply(independent, a);
                Require(!old.IsActive && old.RemovalReason == BuffRemovalReason.Replaced, "replace earliest independent instance");
                Require(buffs.GetInstances().Length == 2, "independent capacity");
                buffs.Advance(4d);
                Require(buffs.GetInstances().Length == 1, "independent expiry");
                buffs.Advance(1d);
                Require(buffs.GetInstances().Length == 0 && actor.Health == 880f, "replacement does not leave old DOT running");

                actor.ResetActor();
                BuffDefinition reject = Keep(BuffTestAssets.Definition("Reject", new BuffEffectDefinition[]
                {
                    dot
                },
                    BuffStackMode.Stack, BuffOverflowMode.Reject, 1));
                buffs.Apply(reject, a);
                buffs.Advance(1d);
                Require(buffs.Apply(reject, a) == null, "reject overflow");
                buffs.Advance(4d);
                Require(buffs.GetInstances().Length == 0, "rejected application does not refresh");

                actor.ResetActor();
                buffs.Apply(poison, a);
                actor.DamageObserved = request =>
                {
                    buffs.Clear();
                };
                buffs.Advance(5d);
                Require(actor.Hits == 1 && buffs.GetInstances().Length == 0, "reentrant dispel prevents further ticks");
                actor.DamageObserved = null;

                actor.ResetActor();
                buffs.Apply(poison, a);
                actor.DamageObserved = request =>
                {
                    if (request.Source.Id == 101)
                    {
                        buffs.RemoveBySource(101);
                        buffs.Apply(poison, b);
                    }
                };
                buffs.Advance(2d);
                Require(actor.Hits == 2 && actor.LastSourceId == 202, "callback application queued at event time");
                actor.DamageObserved = null;

                actor.ResetActor();
                BuffDemoActor enemy = Actor(settings, 1, actor.transform.position + Vector3.right * 2f);
                enemy.gameObject.AddComponent<BoxCollider>();
                BuffDemoActor ally = Actor(settings, 0, actor.transform.position + Vector3.left);
                BuffDemoActor far = Actor(settings, 1, actor.transform.position + Vector3.right * 10f);
                Physics.SyncTransforms();
                buffs.Apply(flame, a);
                buffs.Advance(1d);
                Require(enemy.Hits == 1 && enemy.Health == 990f, "AOE deduplicates multiple colliders");
                Require(ally.Hits == 0 && far.Hits == 0 && actor.Hits == 0, "AOE respects team, radius and owner");
                Require(Mathf.Approximately(actor.Attack, 120f), "composed attribute plus AOE");
                buffs.Clear();
                buffs.Advance(3d);
                Require(enemy.Hits == 1 && Mathf.Approximately(actor.Attack, 100f), "composed cleanup");

                actor.ResetActor();
                BuffComponent other = enemy.GetComponent<BuffComponent>();
                buffs.Apply(poison, a);
                buffs.Apply(poison, a);
                BuffInstance isolated = other.Apply(poison, a);
                Require(isolated.StackCount == 1, "shared definition keeps targets isolated");
                Require(EditorJsonUtility.ToJson(poison) == original, "ScriptableObject unchanged");

            buffs.Apply(attack, a);
            if (!Application.isPlaying)
            {
                buffs.Clear(BuffRemovalReason.OwnerDisabled);
            }

            buffs.enabled = false;
                Require(buffs.GetInstances().Length == 0 && Mathf.Approximately(actor.Attack, 100f), "disable cleans all effects");
                Require(buffs.Apply(poison, a) == null, "disabled owner rejects applications");
                buffs.enabled = true;

                actor.ResetActor();
                settings.MaximumHealth = 5f;
                actor.ResetActor();
                buffs.Apply(poison, a);
                buffs.Advance(5d);
                Require(!actor.IsAlive && actor.Hits == 1 && buffs.GetInstances().Length == 0, "death clears pending DOT");
                bool invalidRejected = false;
                try
                {
                    buffs.Advance(double.NaN);
                }
                catch (ArgumentOutOfRangeException)
                {
                    invalidRejected = true;
                }

                Require(invalidRejected, "invalid delta rejected");
                Require(buffs.Apply(poison, a) == null, "dead owner rejects applications");
                settings.MaximumHealth = 1000f;
                actor.ResetActor();
                var fractionalDot = Keep(BuffTestAssets.Make<DotDamageEffectDefinition>("{\"interval\":0.2,\"damage\":10}"));
                var fractional = Keep(BuffTestAssets.Definition("Fractional", new BuffEffectDefinition[]
                {
                    fractionalDot
                }, duration: 1f));
                buffs.Apply(fractional, a);
                buffs.Advance(1d);
                Require(actor.Hits == 5, "fractional interval includes endpoint despite float rounding");

                actor.ResetActor();
                var refreshOnly = Keep(BuffTestAssets.Definition("RefreshOnly", new BuffEffectDefinition[]
                {
                    dot
                }, BuffStackMode.RefreshOnly));
                BuffInstance refreshedOnly = buffs.Apply(refreshOnly, a);
                buffs.Advance(2d);
                buffs.Apply(refreshOnly, a);
                Require(refreshedOnly.StackCount == 1 && refreshedOnly.RemainingTime == 5d, "refresh-only never adds layers");

                actor.ResetActor();
                var preserve = Keep(BuffTestAssets.Definition("Preserve", new BuffEffectDefinition[]
                {
                    dot
                }, refresh: false));
                BuffInstance preserved = buffs.Apply(preserve, a);
                buffs.Advance(2d);
                buffs.Apply(preserve, a);
                Require(preserved.StackCount == 2 && preserved.RemainingTime == 3d, "stack without refreshing expiry");

                actor.ResetActor();
                var immediateDot = Keep(BuffTestAssets.Make<DotDamageEffectDefinition>("{\"interval\":1,\"damage\":10,\"immediate\":true}"));
                var immediate = Keep(BuffTestAssets.Definition("Immediate", new BuffEffectDefinition[]
                {
                    immediateDot
                }));
                BuffInstance removed = buffs.Apply(immediate, a);
                buffs.Advance(0d);
                Require(actor.Hits == 1, "immediate tick at first scheduler flush");
                Require(buffs.Remove(removed) && !buffs.Remove(removed), "removal is idempotent");

                bool badConfigRejected = false;
                var badEffect = Keep(BuffTestAssets.Make<DotDamageEffectDefinition>("{\"interval\":0}"));
                var badDefinition = Keep(BuffTestAssets.Definition("Bad", new BuffEffectDefinition[]
                {
                    badEffect
                }));
                try
                {
                    buffs.Apply(badDefinition, a);
                }
                catch (ArgumentException)
                {
                    badConfigRejected = true;
                }

                Require(badConfigRejected && buffs.GetInstances().Length == 0, "invalid effect rejected before registration");
                return "BuffSystem PASS: " + checks + " checks.";
            }
            finally
            {
                for (int index = temporary.Count - 1; index >= 0; index--)
                {
                    UnityEngine.Object.DestroyImmediate(temporary[index]);
                }

                temporary.Clear();
            }
        }

        private static T Keep<T>(T value) where T : UnityEngine.Object
        {
            temporary.Add(value);
            return value;
        }

        private static BuffDemoActor Actor(BuffDemoSettings settings, int team, Vector3 position)
        {
            GameObject gameObject = Keep(new GameObject("Buff verification actor"));
            gameObject.transform.position = position;
            gameObject.AddComponent<SphereCollider>();
            BuffDemoActor actor = gameObject.AddComponent<BuffDemoActor>();
            BuffComponent buffs = gameObject.AddComponent<BuffComponent>();
            buffs.AutomaticTick = false;
            buffs.Bind(actor, actor, actor);
            actor.Initialize(settings, team);
            return actor;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("BuffSystem FAIL: " + message);
            }

            checks++;
        }
    }
}
