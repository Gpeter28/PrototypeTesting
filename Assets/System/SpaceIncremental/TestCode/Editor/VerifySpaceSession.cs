using global::System;
using global::System.IO;
using Peter28.System.JsonStorageSystem;
using Peter28.System.UpgradeTreeSystem;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.SpaceIncremental
{
    public static class VerifySpaceSession
    {
        [MenuItem("Tools/Peter28/Space Incremental/Verify domain rules")]
        public static void RunMenu()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            SpaceBalance balance = ScriptableObject.CreateInstance<SpaceBalance>();
            UpgradeTreeAsset tree = CreateTree();
            string folder = Path.Combine(Path.GetTempPath(), "Peter28-SpaceSession-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                Require(UpgradeTreeValidation.Validate(tree).Count == 0, "verification tree matches production validation rules");
                VerifyRuns(balance, tree);
                VerifyTransactions(balance, tree);
                VerifyPersistence(folder);
                return "PASS: fuel, cargo, emergency rescue, idempotent settlement, growth effects, save failure rollback/retry, overflow, JSON roundtrip, backup recovery and schema protection. Temporary test saves only.";
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(balance);
                UnityEngine.Object.DestroyImmediate(tree);
                Directory.Delete(folder, true);
            }
        }

        private static void VerifyRuns(SpaceBalance balance, UpgradeTreeAsset tree)
        {
            int saves = 0;
            int changes = 0;
            SpaceProgress input = new SpaceProgress();
            using (SpaceSession session = new SpaceSession(balance, tree, input, candidate =>
            {
                candidate.Validate();
                saves++;
            }))
            {
                session.Events.Subscribe<SpaceSessionChangedEvent>(change =>
                {
                    Require(ReferenceEquals(change.Session, session), "event carries owning session");
                    changes++;
                });
                Require(session.Phase == SpacePhase.Hangar && session.Progress.Bank == 0, "fresh hangar");
                Require(session.TryLaunch() && !session.TryLaunch(), "launch has a phase gate");
                Require(changes == 1, "one launch event");
                Require(!session.TryBuy("growth", out _), "upgrades locked during flight");
                session.Tick(float.NaN);
                session.Tick(-1f);
                Require(Mathf.Approximately(session.Fuel, session.MaxFuel), "invalid delta cannot change fuel");
                for (int i = 0; i < session.CargoCapacity + 3; i++)
                {
                    session.RecordKill(10);
                }
                Require(session.Cargo == 24 && session.CargoValue == 240 && session.RunKills == 27, "full hold preserves combat but rejects additional cargo");
                Require(changes == 1 && session.Progress.Bank == 0, "kills do not broadcast or deposit money");
                session.Tick(session.MaxFuel);
                Require(session.Phase == SpacePhase.Hangar && session.Fuel == 0f, "fuel exhaustion returns automatically");
                Require(session.Progress.Bank == 240 && session.LastPayout == 240 && saves == 1, "return pays and persists once");
                Require(session.Progress.TotalKills == 27 && session.Progress.CompletedRuns == 1, "run counters committed");
                Require(input.Bank == 0 && input.CompletedRuns == 0, "session does not mutate input save snapshot");
                Require(!session.TryReturn() && saves == 1 && changes == 2, "repeat return cannot double pay");
                Require(session.TryBuy("growth", out _) && session.Progress.Bank == 140, "upgrade spends after successful save");
                Require(session.Rules.State.Level("growth") == 1 && changes == 3, "purchase commits rank and publishes once");
                Require(Mathf.Approximately(session.MaxFuel, 65f) && Mathf.Approximately(session.MaxHull, 120f), "fuel and hull upgrades");
                Require(session.CargoCapacity == 32 && Mathf.Approximately(session.Damage, 16f), "cargo and damage upgrades");
                Require(session.FireInterval < balance.BaseFireInterval && session.DroneCount == 1, "fire rate and drone upgrades");
                Require(Mathf.Approximately(session.SalvageMultiplier, 1.15f), "salvage upgrade");
                Require(session.TryLaunch(), "next flight starts");
                Require(session.LastPayout == 240, "launch retains previous payout for result telemetry");
                session.RecordKill(100);
                session.ApplyDamage(float.PositiveInfinity);
                Require(session.Hull == session.MaxHull, "nonfinite damage rejected");
                session.ApplyDamage(session.MaxHull);
                Require(session.Phase == SpacePhase.Hangar && session.LastPayout == 57, "zero hull rescue pays floor of half cargo value");
                Require(session.Progress.Bank == 197 && session.Progress.CompletedRuns == 2, "emergency payout is permanent once saved");
            }
        }

        private static void VerifyTransactions(SpaceBalance balance, UpgradeTreeAsset tree)
        {
            bool fail = true;
            int changes = 0;
            SpaceProgress seed = new SpaceProgress();
            seed.Bank = 500;
            using (SpaceSession session = new SpaceSession(balance, tree, seed, candidate =>
            {
                if (fail)
                {
                    throw new IOException("injected storage failure");
                }
                candidate.Validate();
            }))
            {
                session.Events.Subscribe<SpaceSessionChangedEvent>(change =>
                {
                    changes++;
                });
                SpaceProgress before = session.Progress;
                UpgradeTreeRules beforeRules = session.Rules;
                Require(!session.TryBuy("growth", out _), "save failure rejects purchase");
                Require(ReferenceEquals(before, session.Progress) && ReferenceEquals(beforeRules, session.Rules), "failed purchase keeps all committed references");
                Require(session.Progress.Bank == 500 && session.Rules.State.Level("growth") == 0 && changes == 0, "failed purchase keeps bank/rank and emits no event");
                Require(session.TryLaunch(), "rollback session can launch");
                session.RecordKill(11);
                session.ApplyDamage(session.MaxHull);
                Require(session.Phase == SpacePhase.SettlementPending && session.Progress.Bank == 500, "failed rescue holds pending settlement");
                Require(session.Progress.CompletedRuns == 0 && session.CargoValue == 11 && changes == 2, "failed settlement retains haul and publishes pending state once");
                Require(!session.TryLaunch() && !session.TryBuy("growth", out _), "pending settlement locks further runs and purchases");
                fail = false;
                Require(session.TryReturn(false) && session.LastPayout == 5, "retry keeps original emergency multiplier");
                Require(session.Progress.Bank == 505 && session.Progress.CompletedRuns == 1 && changes == 3, "retry commits once");
                Require(!session.TryReturn() && session.Progress.Bank == 505, "retry cannot be duplicated");
                Require(session.TryBuy("growth", out _) && session.Progress.Bank == 405, "purchase succeeds after storage recovers");
            }
            seed.Bank = int.MaxValue;
            using (SpaceSession overflow = new SpaceSession(balance, tree, seed, candidate =>
            {
                throw new InvalidOperationException("overflow must reject before persistence");
            }))
            {
                overflow.TryLaunch();
                overflow.RecordKill(10);
                Require(!overflow.TryReturn() && overflow.Progress.Bank == int.MaxValue, "bank overflow cannot wrap or overwrite progress");
                Require(overflow.Phase == SpacePhase.SettlementPending && overflow.Progress.CompletedRuns == 0, "overflow leaves retryable uncommitted run");
            }
        }

        private static void VerifyPersistence(string folder)
        {
            string path = Path.Combine(folder, "progress.json");
            SpaceSaveRepository repository = new SpaceSaveRepository(path);
            SpaceProgress progress = repository.Load(out _);
            Require(progress.Bank == 0 && progress.SchemaVersion == 1, "missing save starts fresh");
            progress.Bank = 200;
            progress.TreeState.SetLevel("growth", 1);
            repository.Save(progress);
            SpaceProgress restored = repository.Load(out _);
            Require(restored.Bank == 200 && restored.TreeState.Level("growth") == 1, "save/load roundtrip");
            progress.Bank = 300;
            repository.Save(progress);
            Require(JsonStorage.Read<SpaceProgress>(repository.BackupPath).Bank == 200, "backup is previous valid committed save");
            File.WriteAllText(path, "broken JSON");
            restored = repository.Load(out string recoveryMessage);
            Require(restored.Bank == 200 && recoveryMessage.Contains("备份"), "corrupt primary recovers valid backup");
            restored.Bank = 250;
            repository.Save(restored);
            Require(repository.Load(out _).Bank == 250 && JsonStorage.Read<SpaceProgress>(repository.BackupPath).Bank == 200, "repair does not poison backup with corrupt primary");
            File.WriteAllText(path, "{\"SchemaVersion\":2,\"Bank\":999}");
            string future = File.ReadAllText(path);
            RequireThrows(() =>
            {
                repository.Load(out _);
            }, "future primary refuses fallback");
            Require(!repository.CanWrite, "future save locks repository");
            RequireThrows(() =>
            {
                repository.Save(restored);
            }, "future primary cannot be overwritten");
            Require(File.ReadAllText(path) == future, "future primary bytes preserved");
            string secondPath = Path.Combine(folder, "backup-future.json");
            SpaceSaveRepository second = new SpaceSaveRepository(secondPath);
            second.Save(new SpaceProgress());
            File.WriteAllText(second.BackupPath, "{\"SchemaVersion\":3}");
            RequireThrows(() =>
            {
                second.Load(out _);
            }, "future backup also blocks loading older primary");
            RequireThrows(() =>
            {
                second.Save(new SpaceProgress());
            }, "future backup also blocks writes before changing primary");
            Require(JsonStorage.Read<SpaceProgress>(secondPath).SchemaVersion == 1, "future backup does not alter primary");
            string invalidPath = Path.Combine(folder, "unsupported.json");
            File.WriteAllText(invalidPath, "{\"SchemaVersion\":0}");
            SpaceSaveRepository invalid = new SpaceSaveRepository(invalidPath);
            RequireThrows(() =>
            {
                invalid.Load(out _);
            }, "unsupported old schema without backup is rejected");
            File.WriteAllText(invalid.BackupPath, "broken backup");
            RequireThrows(() =>
            {
                invalid.Load(out _);
            }, "both invalid files cannot silently reset progress");
            string missingSchemaPath = Path.Combine(folder, "missing-schema.json");
            File.WriteAllText(missingSchemaPath, "{}");
            SpaceSaveRepository missingSchema = new SpaceSaveRepository(missingSchemaPath);
            RequireThrows(() =>
            {
                missingSchema.Load(out _);
            }, "missing schema cannot silently create a fresh progress");
        }

        private static UpgradeTreeAsset CreateTree()
        {
            UpgradeTreeAsset tree = ScriptableObject.CreateInstance<UpgradeTreeAsset>();
            tree.Title = "Verification tree";
            tree.RootId = "root";
            UpgradeNode root = new UpgradeNode();
            root.Id = "root";
            root.Title = "Root";
            root.StartsUnlocked = true;
            tree.Nodes.Add(root);
            UpgradeNode growth = new UpgradeNode();
            growth.Id = "growth";
            growth.Title = "Growth";
            growth.Cost = 100;
            growth.MaxLevel = 10;
            growth.Prerequisites.Add(new UpgradePrerequisite
            {
                NodeId = "root",
                Level = 1
            });
            string[] keys =
            {
                "damage",
                "fireRate",
                "hull",
                "fuel",
                "cargo",
                "salvage",
                "drones"
            };
            foreach (string key in keys)
            {
                growth.Effects.Add(new UpgradeEffect
                {
                    Stat = key,
                    Amount = 1f
                });
            }
            tree.Nodes.Add(growth);
            return tree;
        }

        private static void RequireThrows(Action action, string description)
        {
            try
            {
                action();
            }
            catch (InvalidDataException)
            {
                return;
            }
            throw new InvalidOperationException("Space verification failed: " + description);
        }

        private static void Require(bool passed, string description)
        {
            if (!passed)
            {
                throw new InvalidOperationException("Space verification failed: " + description);
            }
        }
    }
}
