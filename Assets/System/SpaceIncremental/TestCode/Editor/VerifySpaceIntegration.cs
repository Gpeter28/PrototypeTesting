using global::System;
using global::System.Collections.Generic;
using global::System.IO;
using global::System.Reflection;
using Peter28.System.JsonStorageSystem;
using Peter28.System.UpgradeTreeSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Peter28.System.SpaceIncremental
{
    public static class VerifySpaceIntegration
    {
        private const float StepTime = 1f / 60f;
        private const string DataPath = "Assets/System/SpaceIncremental/TestCode/Data/";
        private const string DamageUpgradeId = "space.weapon.damage";
        private static int checks;

        [MenuItem("Tools/Peter28/Space Incremental/Verify integration in Play Mode")]
        public static void RunMenu()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            checks = 0;
            Check(Application.isPlaying, "Integration verification requires Play Mode.");
            SpaceBalance template = AssetDatabase.LoadAssetAtPath<SpaceBalance>(DataPath + "SpaceBalance.asset");
            UpgradeTreeAsset tree = AssetDatabase.LoadAssetAtPath<UpgradeTreeAsset>(DataPath + "SpaceUpgradeTree.asset");
            Check(template != null && tree != null, "The real demo balance and upgrade tree are available.");
            string fileName = "space-integration-verification-" + Guid.NewGuid().ToString("N") + ".json";
            string savePath = JsonStorage.PersistentPath(fileName);
            Check(!File.Exists(savePath) && !File.Exists(savePath + ".bak"), "Verification uses a fresh unique save path.");
            bool previousBackground = Application.runInBackground;
            float sourceSpawnRate = template.SpawnPerSecond;
            float sourceFuelSeconds = template.FuelSeconds;
            int sourceEnemyCap = template.EnemyCap;
            SpaceBalance balance = UnityEngine.Object.Instantiate(template);
            GameObject root = null;
            try
            {
                balance.name = "Temporary Space Integration Balance";
                balance.SpawnPerSecond = 0f;
                balance.EnemyCap = 1200;
                balance.FuelSeconds = 300f;
                SpaceGame game = CreateGame(balance, tree, fileName, out root);
                Check(game.Session.Phase == SpacePhase.Hangar && game.Session.Progress.Bank == 0,
                    "Awake initializes a new Hangar session with zero bank.");
                Check(game.Session.Progress.CompletedRuns == 0 && game.Session.Progress.TotalKills == 0,
                    "The temporary profile has no previous runs or kills.");
                Check(!File.Exists(savePath), "Loading a new profile does not create or overwrite a save.");

                VerifyMovement(game);
                VerifyEconomyAndReload(game, balance, tree, fileName, savePath);
                VerifyFullCargo(game);
                VerifyFuelAndRescue(game, savePath);
                VerifyFrameBudget(game);
                VerifyEntityScale(game);
                VerifyKeyboardInput(game, savePath);
                VerifyHudLifecycle(game);
                Check(template.SpawnPerSecond == sourceSpawnRate && template.FuelSeconds == sourceFuelSeconds
                    && template.EnemyCap == sourceEnemyCap, "The source balance remains unchanged after clone overrides.");
                return "SPACE_INTEGRATION_VERIFICATION_OK: " + checks
                    + " checks; Awake, keyboard input, normalized movement, automatic fire, cargo, settlement, upgrade/reload, fuel/rescue, frame budget and 1200 entities without GameObject growth. Unique temporary save only.";
            }
            finally
            {
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
                UnityEngine.Object.DestroyImmediate(balance);
                Application.runInBackground = previousBackground;
                DeleteTemporarySave(savePath);
                DeleteTemporarySave(savePath + ".bak");
            }
        }

        private static void VerifyHudLifecycle(SpaceGame game)
        {
            const string folder = "Assets/System/SpaceIncremental/TestCode/";
            GameObject view = new GameObject("Temporary Shipyard HUD");
            try
            {
                view.SetActive(false);
                UIDocument document = view.AddComponent<UIDocument>();
                document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(folder + "SpacePanel.asset");
                document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(folder + "SpaceHud.uxml");
                SpaceHud hud = view.AddComponent<SpaceHud>();
                hud.Game = game;
                view.SetActive(true);
                hud.SendMessage("Update");
                Button original = document.rootVisualElement.Q<Button>("launch");
                int count = document.rootVisualElement.Q("upgrades").childCount;
                Check(count > 0, "HUD has upgrade controls.");
                hud.enabled = false;
                Submit(original);
                Check(game.Session.Phase == SpacePhase.Hangar, "Disabled HUD no longer receives button events.");
                hud.enabled = true;
                hud.SendMessage("Update");
                Check(document.rootVisualElement.Q("upgrades").childCount == count, "Re-enabling HUD creates no duplicate upgrades.");
                view.SetActive(false);
                view.SetActive(true);
                hud.SendMessage("Update");
                Check(document.rootVisualElement.Q("upgrades").childCount == count, "Reactivated document binds its upgrade controls.");
                Submit(document.rootVisualElement.Q<Button>("launch"));
                Check(game.Session.Phase == SpacePhase.Flying, "Launch on the reactivated visual tree reaches the game.");
                Check(game.Return(), "HUD verification returns to hangar.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(view);
            }
        }

        private static void Submit(Button button)
        {
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        private static SpaceGame CreateGame(SpaceBalance balance, UpgradeTreeAsset tree, string fileName, out GameObject root)
        {
            root = new GameObject("Temporary Space Integration Verification");
            root.SetActive(false);
            SpaceGame game = root.AddComponent<SpaceGame>();
            game.Balance = balance;
            game.UpgradeTree = tree;
            game.SaveFileName = fileName;
            root.SetActive(true);
            game.enabled = false;
            Check(string.IsNullOrEmpty(game.StartupError) && game.Session != null && game.Combat != null,
                "SpaceGame initializes through its real Awake boundary.");
            return game;
        }

        private static void BeginFlight(SpaceGame game)
        {
            Check(game.Launch(), "A Hangar session launches successfully.");
            Check(!game.Launch(), "Launching an already active flight is rejected.");
            // Launch intentionally starts with a spawn budget even when the configured rate is zero.
            game.TickFrame(StepTime, Vector2.zero);
            game.Combat.Reset();
            Check(game.Session.Phase == SpacePhase.Flying && game.Combat.EnemyCount == 0,
                "The initial spawn budget is consumed before deterministic target checks.");
        }

        private static void VerifyMovement(SpaceGame game)
        {
            BeginFlight(game);
            Vector2 start = game.PlayerPosition;
            game.TickFrame(StepTime, new Vector2(1f, 1f));
            float travelled = Vector2.Distance(start, game.PlayerPosition);
            Near(travelled, game.Balance.MoveSpeed * StepTime, 0.0001f,
                "Diagonal movement is normalized before simulation.");
            float limit = Mathf.Max(2f, game.Balance.ArenaHalfExtent - 1f);
            int frames = Mathf.CeilToInt(limit * 3f / (game.Balance.MoveSpeed * StepTime)) + 4;
            for (int i = 0; i < frames; i++)
            {
                game.TickFrame(StepTime, new Vector2(100f, -100f));
            }
            Near(game.PlayerPosition.magnitude, limit, 0.0001f, "Movement clamps to the circular arena boundary.");
            Check(game.PlayerPosition.x > 0f && game.PlayerPosition.y < 0f,
                "Clamped movement retains the requested right/down direction.");
            Check(game.Return() && game.Session.LastPayout == 0, "An empty flight returns without creating money.");
        }

        private static void VerifyEconomyAndReload(SpaceGame game, SpaceBalance balance, UpgradeTreeAsset tree,
            string fileName, string savePath)
        {
            BeginFlight(game);
            int cooldownFrames = Mathf.CeilToInt(game.Session.FireInterval / StepTime) + 2;
            for (int i = 0; i < cooldownFrames; i++)
            {
                game.TickFrame(StepTime, Vector2.zero);
            }
            int shotsBefore = game.ShotsFired;
            game.Combat.SpawnEnemy(Vector2.zero, 1f, 0f, 0.1f, 8);
            game.TickFrame(StepTime, Vector2.zero);
            Check(game.ShotsFired == shotsBefore && game.Combat.BulletCount == 0,
                "A target at the player origin does not create a zero-direction projectile.");
            Check(Finite(game.PlayerPosition) && Finite(game.PlayerDirection),
                "Zero aiming displacement keeps player presentation values finite.");
            game.Combat.Reset();
            for (int i = 0; i < 8; i++)
            {
                ShootTarget(game, 8);
            }
            Check(game.ShotsFired > shotsBefore && game.Session.RunKills == 8,
                "The real automatic weapon kills all eight deterministic targets.");
            Check(game.Session.Cargo == 8 && game.Session.CargoValue == 64,
                "Combat kill values reach the session cargo through TickFrame.");
            int bankBefore = game.Session.Progress.Bank;
            int runsBefore = game.Session.Progress.CompletedRuns;
            Check(game.Return(), "Normal return settles the flight.");
            Check(game.Session.Phase == SpacePhase.Hangar && game.Session.LastPayout == 64,
                "Normal return pays the full cargo value.");
            Check(game.Session.Progress.Bank == bankBefore + 64 && game.Session.Progress.CompletedRuns == runsBefore + 1,
                "Settlement updates money and completed runs exactly once.");
            Check(game.Combat.EnemyCount == 0 && game.Combat.BulletCount == 0,
                "Returning clears the live combat world.");
            int settledBank = game.Session.Progress.Bank;
            Check(!game.Return() && game.Session.Progress.Bank == settledBank,
                "Repeated return cannot pay the same cargo again.");
            SpaceProgress settled = LoadSave(savePath);
            Check(settled.Bank == settledBank && settled.CompletedRuns == game.Session.Progress.CompletedRuns
                && settled.TotalKills == game.Session.Progress.TotalKills, "Settlement survives a disk round trip.");

            float damageBefore = game.Session.Damage;
            Check(game.Buy(DamageUpgradeId, out string reason), "The real damage upgrade can be bought: " + reason);
            Check(game.Session.Damage > damageBefore && game.Session.Progress.Bank >= 24,
                "Buying damage raises the combat stat and leaves at least 24 credits available.");
            SpaceProgress upgraded = LoadSave(savePath);
            Check(upgraded.TreeState.Level(DamageUpgradeId) == 1 && upgraded.Bank == game.Session.Progress.Bank,
                "The purchased upgrade rank and remaining bank are persisted.");

            GameObject reloadRoot = null;
            try
            {
                SpaceGame reloaded = CreateGame(balance, tree, fileName, out reloadRoot);
                Check(reloaded.Session.Progress.Bank == game.Session.Progress.Bank
                    && reloaded.Session.Progress.TreeState.Level(DamageUpgradeId) == 1,
                    "A second SpaceGame reconstructs the profile through Awake.");
                Near(reloaded.Session.Damage, game.Session.Damage, 0.0001f,
                    "The purchased damage effect is restored from the saved rank.");
            }
            finally
            {
                if (reloadRoot != null)
                {
                    UnityEngine.Object.DestroyImmediate(reloadRoot);
                }
            }
        }

        private static void VerifyFullCargo(SpaceGame game)
        {
            BeginFlight(game);
            int capacity = game.Session.CargoCapacity;
            for (int i = 0; i < capacity; i++)
            {
                ShootTarget(game, 8);
            }
            int fullValue = game.Session.CargoValue;
            int fullKills = game.Session.RunKills;
            ShootTarget(game, 8);
            ShootTarget(game, 8);
            Check(game.Session.Cargo == capacity && game.Session.CargoValue == fullValue,
                "A full cargo hold cannot gain more value from later kills.");
            Check(game.Session.RunKills == fullKills + 2 && game.Session.Phase == SpacePhase.Flying,
                "Kills continue to count after cargo is full and do not force return.");
            Check(game.Return() && game.Session.LastPayout == fullValue, "Full cargo settles its capped value.");
        }

        private static void VerifyFuelAndRescue(SpaceGame game, string savePath)
        {
            BeginFlight(game);
            ShootTarget(game, 8);
            int bankBefore = game.Session.Progress.Bank;
            int runsBefore = game.Session.Progress.CompletedRuns;
            game.TickFrame(game.Session.Fuel + 5f, Vector2.zero);
            Check(game.Session.Fuel == 0f && game.Session.Phase == SpacePhase.Hangar,
                "Fuel exhaustion returns through the frame/session boundary.");
            Check(game.Session.LastPayout == 8 && game.Session.Progress.Bank == bankBefore + 8
                && game.Session.Progress.CompletedRuns == runsBefore + 1,
                "Fuel exhaustion makes one normal settlement.");
            Check(game.Combat.EnemyCount == 0 && game.Combat.BulletCount == 0,
                "Automatic fuel return clears combat state.");

            BeginFlight(game);
            ShootTarget(game, 8);
            ShootTarget(game, 8);
            bankBefore = game.Session.Progress.Bank;
            runsBefore = game.Session.Progress.CompletedRuns;
            game.Session.ApplyDamage(game.Session.Hull);
            game.TickFrame(StepTime, Vector2.zero);
            Check(game.Session.Hull == 0f && game.Session.Phase == SpacePhase.Hangar,
                "Zero hull triggers emergency rescue independently of fuel exhaustion.");
            Check(game.Session.LastPayout == 8 && game.Session.Progress.Bank == bankBefore + 8
                && game.Session.Progress.CompletedRuns == runsBefore + 1,
                "Emergency rescue preserves exactly half of the 16-credit cargo.");
            Check(!game.Return() && game.Session.Progress.Bank == bankBefore + 8,
                "Rescue settlement is also idempotent.");
            Check(LoadSave(savePath).Bank == game.Session.Progress.Bank, "Automatic settlements reach the temporary save.");
        }

        private static void VerifyFrameBudget(SpaceGame game)
        {
            BeginFlight(game);
            game.Combat.SpawnEnemy(new Vector2(10f, 0f), 1000000f, 1f, 0.2f, 0);
            List<SpaceRenderItem> enemies = new List<SpaceRenderItem>();
            List<SpaceRenderItem> bullets = new List<SpaceRenderItem>();
            float fuelBefore = game.Session.Fuel;
            float elapsedBefore = game.Session.Elapsed;
            game.TickFrame(0.75f, Vector2.zero);
            game.Combat.CopyRenderData(enemies, bullets);
            Near(fuelBefore - game.Session.Fuel, 0.75f, 0.0001f, "Fuel uses real elapsed time during a long frame.");
            Near(game.Session.Elapsed - elapsedBefore, 0.75f, 0.0001f, "The flight clock also uses real elapsed time.");
            Check(game.DroppedSimulationFrames > 0 && enemies.Count == 1,
                "A long frame reports dropped simulation time and keeps its test enemy alive.");
            float moved = Vector2.Distance(enemies[0].Position, new Vector2(10f, 0f));
            Check(moved > 0f && moved <= 8f * StepTime + 0.0001f,
                "Combat advances no more than eight fixed steps during the 0.75-second frame.");
            Check(game.Return(), "The frame-budget test flight returns normally.");
        }

        private static void VerifyEntityScale(SpaceGame game)
        {
            game.Combat.Reset();
            int objectsBefore = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include,
                FindObjectsSortMode.None).Length;
            for (int i = 0; i < 1200; i++)
            {
                Vector2 position = new Vector2(i % 40 - 20, i / 40 + 10);
                game.Combat.SpawnEnemy(position, 10f, 0f, 0.2f, 1);
            }
            int objectsAfter = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include,
                FindObjectsSortMode.None).Length;
            Check(game.Combat.EnemyCount == 1200, "The integrated combat world holds 1200 enemy entities.");
            Check(objectsBefore == objectsAfter, "Enemy entity growth does not create any GameObjects.");
            game.Combat.Reset();
            Check(game.Combat.EnemyCount == 0 && game.Combat.BulletCount == 0, "Scale-test entities are reset.");
        }

        private static void VerifyKeyboardInput(SpaceGame game, string savePath)
        {
            MethodInfo update = typeof(SpaceGame).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            Check(update != null && Time.unscaledDeltaTime > 0f, "A live Play Mode frame is available for input verification.");
            Keyboard previousKeyboard = Keyboard.current;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                int bankBefore = game.Session.Progress.Bank;
                SendKeyboardFrame(game, update, keyboard, new KeyboardState(Key.Space));
                Check(game.Session.Phase == SpacePhase.Flying, "A real Space key event launches through Update.");
                game.TickFrame(StepTime, Vector2.zero);
                game.Combat.Reset();
                Vector2 start = game.PlayerPosition;
                for (int i = 0; i < 120 && game.PlayerPosition.y <= start.y; i++)
                {
                    SendKeyboardFrame(game, update, keyboard, new KeyboardState(Key.W));
                }
                Check(game.PlayerPosition.y > start.y, "A real W key event moves the ship through Update.");
                SendKeyboardFrame(game, update, keyboard, new KeyboardState());
                SendKeyboardFrame(game, update, keyboard, new KeyboardState(Key.R));
                Check(game.Session.Phase == SpacePhase.Hangar && game.Session.Progress.Bank == bankBefore,
                    "A real R key event returns through Update without inventing cargo value.");
                Check(LoadSave(savePath).Bank == bankBefore, "Keyboard return saves only the temporary profile.");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                if (previousKeyboard != null && previousKeyboard.added)
                {
                    previousKeyboard.MakeCurrent();
                }
            }
        }

        private static void SendKeyboardFrame(SpaceGame game, MethodInfo update, Keyboard keyboard, KeyboardState state)
        {
            InputSystem.QueueStateEvent(keyboard, state);
            InputSystem.Update();
            keyboard.MakeCurrent();
            update.Invoke(game, null);
        }

        private static void ShootTarget(SpaceGame game, int value)
        {
            int killsBefore = game.Session.RunKills;
            game.Combat.SpawnEnemy(new Vector2(0f, 6f), 1f, 0f, 0.3f, value);
            for (int i = 0; i < 240 && game.Session.RunKills == killsBefore; i++)
            {
                game.TickFrame(StepTime, Vector2.zero);
            }
            Check(game.Session.Phase == SpacePhase.Flying && game.Session.RunKills == killsBefore + 1,
                "Automatic fire produces one target kill through the real frame pipeline.");
            Check(game.Combat.EnemyCount == 0, "The killed test target leaves the combat world.");
        }

        private static SpaceProgress LoadSave(string savePath)
        {
            Check(File.Exists(savePath), "The unique temporary save exists.");
            SpaceSaveRepository repository = new SpaceSaveRepository(savePath);
            return repository.Load(out _);
        }

        private static bool Finite(Vector2 value)
        {
            return !float.IsNaN(value.x) && !float.IsInfinity(value.x)
                && !float.IsNaN(value.y) && !float.IsInfinity(value.y);
        }

        private static void Near(float actual, float expected, float tolerance, string message)
        {
            Check(Mathf.Abs(actual - expected) <= tolerance, message + " Actual: " + actual + "; expected: " + expected);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("Space integration verification failed: " + message);
            }
            checks++;
        }

        private static void DeleteTemporarySave(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
