using global::System;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Mathematics;

namespace Peter28.System.SpaceIncremental
{
    public sealed class SpaceGame : MonoBehaviour
    {
        public SpaceBalance Balance;
        public Peter28.System.UpgradeTreeSystem.UpgradeTreeAsset UpgradeTree;
        public SpaceFleetRenderer Fleet;
        public string SaveFileName = "space-incremental-progress-v1.json";

        public SpaceSession Session { get; private set; }
        public SpaceCombatWorld Combat { get; private set; }
        public Vector2 PlayerPosition { get; private set; }
        public Vector2 PlayerDirection { get; private set; } = Vector2.up;
        public string StartupError { get; private set; }
        public string SaveNotice { get; private set; }
        public int DroppedSimulationFrames { get; private set; }
        public int ShotsFired { get; private set; }

        private const float FixedStep = 1f / 60f;
        private const int MaximumStepsPerFrame = 8;
        private float accumulator;
        private float spawnBudget;
        private float shotTimer;
        private float droneTimer;
        private float combatTime;
        private Unity.Mathematics.Random random;
        private SpacePhase previousPhase;

        private void Awake()
        {
            try
            {
                if (Balance == null || UpgradeTree == null)
                {
                    throw new InvalidOperationException("Missing balance or upgrade tree configuration.");
                }
                string path = Peter28.System.JsonStorageSystem.JsonStorage.PersistentPath(SaveFileName);
                SpaceSaveRepository repository = new SpaceSaveRepository(path);
                SpaceProgress progress = repository.Load(out string notice);
                SaveNotice = notice;
                Session = new SpaceSession(Balance, UpgradeTree, progress, repository.Save);
                Combat = new SpaceCombatWorld(Balance.EnemyCap, 1024, 731u);
                random = new Unity.Mathematics.Random(731u);
                previousPhase = Session.Phase;
                Application.runInBackground = true;
            }
            catch (Exception exception)
            {
                StartupError = exception.Message;
                Debug.LogError("[SpaceIncremental] Initialization failed: " + exception.Message);
            }
        }

        private void Update()
        {
            if (Session == null || Combat == null || !string.IsNullOrEmpty(StartupError))
            {
                return;
            }
            Keyboard keyboard = Keyboard.current;
            Vector2 move = Vector2.zero;
            if (keyboard != null)
            {
                move.x = Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
                    keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
                move.y = Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                    keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
                if (keyboard.spaceKey.wasPressedThisFrame && Session.Phase == SpacePhase.Hangar)
                {
                    Launch();
                }
                if ((keyboard.rKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                    && Session.Phase != SpacePhase.Hangar)
                {
                    Return();
                }
            }
            TickFrame(Time.unscaledDeltaTime, move);
        }

        public bool Launch()
        {
            if (Session == null || Combat == null || !Session.TryLaunch())
            {
                return false;
            }
            Combat.Reset();
            PlayerPosition = Vector2.zero;
            PlayerDirection = Vector2.up;
            accumulator = 0f;
            spawnBudget = 10f;
            shotTimer = 0f;
            droneTimer = 0f;
            combatTime = 0f;
            ShotsFired = 0;
            DroppedSimulationFrames = 0;
            previousPhase = Session.Phase;
            return true;
        }

        public bool Return()
        {
            if (Session == null)
            {
                return false;
            }
            bool success = Session.TryReturn();
            if (success)
            {
                Combat.Reset();
            }
            return success;
        }

        public bool Buy(string id, out string reason)
        {
            if (Session == null)
            {
                reason = StartupError ?? "Game is not ready.";
                return false;
            }
            return Session.TryBuy(id, out reason);
        }

        // The same clock/input boundary is used by Update and deterministic integration checks.
        public void TickFrame(float elapsed, Vector2 movement)
        {
            if (Session == null || Combat == null || float.IsNaN(elapsed) || float.IsInfinity(elapsed) || elapsed <= 0f)
            {
                return;
            }
            Session.Tick(elapsed);
            if (Session.Phase != SpacePhase.Flying)
            {
                if (previousPhase == SpacePhase.Flying)
                {
                    Combat.Reset();
                }
                previousPhase = Session.Phase;
                return;
            }
            accumulator += elapsed;
            int steps = 0;
            Vector2 direction = Vector2.ClampMagnitude(movement, 1f);
            while (accumulator >= FixedStep && steps < MaximumStepsPerFrame && Session.Phase == SpacePhase.Flying)
            {
                Step(FixedStep, direction);
                accumulator -= FixedStep;
                steps++;
            }
            if (accumulator >= FixedStep)
            {
                accumulator %= FixedStep;
                DroppedSimulationFrames++;
            }
            if (Session.Phase != SpacePhase.Flying)
            {
                Combat.Reset();
            }
            previousPhase = Session.Phase;
        }

        private void Step(float deltaTime, Vector2 movement)
        {
            combatTime += deltaTime;
            PlayerPosition += movement * Balance.MoveSpeed * deltaTime;
            float limit = Mathf.Max(2f, Balance.ArenaHalfExtent - 1f);
            PlayerPosition = Vector2.ClampMagnitude(PlayerPosition, limit);
            SpawnEnemies(deltaTime);
            shotTimer -= deltaTime;
            droneTimer -= deltaTime;
            if (shotTimer <= 0f && Combat.TryFindTarget(PlayerPosition, 23f, out Vector2 target))
            {
                Vector2 aim = target - PlayerPosition;
                if (aim.sqrMagnitude > 0.000001f)
                {
                    PlayerDirection = aim.normalized;
                    Combat.SpawnBullet(PlayerPosition + PlayerDirection * 0.7f, PlayerDirection,
                        Balance.BulletSpeed, Session.Damage);
                    ShotsFired++;
                }
                shotTimer = Session.FireInterval;
            }
            if (Session.DroneCount > 0 && droneTimer <= 0f)
            {
                for (int i = 0; i < Session.DroneCount; i++)
                {
                    Vector2 origin = DronePosition(i);
                    if (Combat.TryFindTarget(origin, 20f, out Vector2 droneTarget)
                        && (droneTarget - origin).sqrMagnitude > 0.000001f)
                    {
                        Combat.SpawnBullet(origin, droneTarget - origin, Balance.BulletSpeed,
                            Session.Damage * 0.55f, 0.1f);
                        ShotsFired++;
                    }
                }
                droneTimer = Session.FireInterval * 1.6f;
            }
            SpaceCombatResult result = Combat.Step(deltaTime, PlayerPosition);
            for (int i = 0; i < Combat.KillValues.Count; i++)
            {
                Session.RecordKill(Combat.KillValues[i]);
            }
            if (result.PlayerDamage > 0f)
            {
                Session.ApplyDamage(result.PlayerDamage);
            }
        }

        private void SpawnEnemies(float deltaTime)
        {
            float pressure = 1f + Mathf.Min(combatTime / 60f, 2f);
            spawnBudget = Mathf.Min(spawnBudget + Balance.SpawnPerSecond * pressure * deltaTime, 32f);
            int count = Mathf.FloorToInt(spawnBudget);
            spawnBudget -= count;
            for (int i = 0; i < count; i++)
            {
                if (Combat.EnemyCount >= Balance.EnemyCap)
                {
                    break;
                }
                float angle = random.NextFloat(0f, Mathf.PI * 2f);
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float distance = random.NextFloat(17f, 23f);
                Vector2 spawn = PlayerPosition + offset * distance;
                int kind = random.NextInt(0, 10);
                if (kind < 6)
                {
                    Combat.SpawnEnemy(spawn, 16f, 1.5f, 0.38f, 6, 0);
                }
                else if (kind < 9)
                {
                    Combat.SpawnEnemy(spawn, 24f, 2.4f, 0.32f, 9, 1);
                }
                else
                {
                    Combat.SpawnEnemy(spawn, 48f, 0.9f, 0.65f, 16, 2);
                }
            }
        }

        public Vector2 DronePosition(int index)
        {
            float angle = combatTime * 1.3f + index * Mathf.PI * 2f / Mathf.Max(1, Session.DroneCount);
            return PlayerPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.8f;
        }

        private static float Axis(bool positive, bool negative)
        {
            return (positive ? 1f : 0f) - (negative ? 1f : 0f);
        }

        private void OnDestroy()
        {
            if (Combat != null)
            {
                Combat.Dispose();
                Combat = null;
            }
            if (Session != null)
            {
                Session.Dispose();
                Session = null;
            }
        }
    }
}
