using global::System;
using global::System.Collections.Generic;
using Unity.Entities;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.SpaceIncremental
{
    public static class VerifySpaceCombat
    {
        private const float StepTime = 1f / 60f;
        private static int checks;

        [MenuItem("Tools/Peter28/Space Incremental/Verify Combat")]
        public static void MenuRun()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            checks = 0;
            VerifyMovementAndSeparation();
            VerifySweepsAndRewards();
            VerifyLifetimeAndLimits();
            VerifyScaleAndDisposal();
            VerifyExternalWorldDisposal();
            return "SPACE_COMBAT_VERIFICATION_OK: " + checks + " checks; isolated Entities World, spatial grid, swept collisions, capacity and lifecycle.";
        }

        private static void VerifyMovementAndSeparation()
        {
            List<SpaceRenderItem> enemies = new List<SpaceRenderItem>();
            List<SpaceRenderItem> bullets = new List<SpaceRenderItem>();
            using (SpaceCombatWorld combat = new SpaceCombatWorld())
            {
                Check(combat.IsCreated && combat.EnemyCount == 0 && combat.BulletCount == 0, "A new isolated world starts empty.");
                SpaceCombatResult empty = combat.Step(StepTime, Vector2.zero);
                Check(empty.Kills == 0 && empty.SalvageValue == 0 && empty.PlayerDamage == 0f, "Empty ticks have no effects.");
                combat.SpawnEnemy(new Vector2(5f, 0f), 10f, 6f, 0.3f, 2);
                combat.Step(StepTime, Vector2.zero);
                combat.CopyRenderData(enemies, bullets);
                Check(Mathf.Abs(enemies[0].Position.x - 4.9f) < 0.0001f, "Enemies move towards the player using the supplied step.");
                Check(combat.TryFindTarget(Vector2.zero, 5f, out Vector2 target) && target.x > 4.8f, "Targeting reads current entity state.");
                Check(!combat.TryFindTarget(Vector2.zero, 1f, out target), "Targeting respects its range.");
                combat.Reset();
                combat.SpawnEnemy(new Vector2(-5f, -5f), 10f, 0f, 0.5f, 2, 1);
                combat.SpawnEnemy(new Vector2(-5f, -5f), 10f, 0f, 0.5f, 2, 2);
                combat.Step(StepTime, Vector2.zero);
                combat.CopyRenderData(enemies, bullets);
                Check(Vector2.Distance(enemies[0].Position, enemies[1].Position) > 0.1f, "Exactly overlapping enemies get stable nonzero separation.");
                Vector2 midpoint = (enemies[0].Position + enemies[1].Position) * 0.5f;
                Check(Vector2.Distance(midpoint, new Vector2(-5f, -5f)) < 0.0001f, "Symmetric separation reads a shared snapshot.");
                Vector2 first = enemies[0].Position;
                combat.Reset();
                combat.SpawnEnemy(new Vector2(-5f, -5f), 10f, 0f, 0.5f, 2, 1);
                combat.SpawnEnemy(new Vector2(-5f, -5f), 10f, 0f, 0.5f, 2, 2);
                combat.Step(StepTime, Vector2.zero);
                combat.CopyRenderData(enemies, bullets);
                Check(Vector2.Distance(first, enemies[0].Position) < 0.0001f, "Reset restores deterministic overlap directions.");
            }
        }

        private static void VerifySweepsAndRewards()
        {
            List<SpaceRenderItem> enemies = new List<SpaceRenderItem>();
            List<SpaceRenderItem> bullets = new List<SpaceRenderItem>();
            Vector2 player = new Vector2(0f, -20f);
            using (SpaceCombatWorld combat = new SpaceCombatWorld())
            {
                combat.SpawnEnemy(new Vector2(5f, 0f), 2f, 0f, 0.3f, 11, 2);
                combat.SpawnEnemy(new Vector2(3f, 0f), 2f, 0f, 0.3f, 7, 1);
                combat.SpawnBullet(Vector2.zero, Vector2.right, 600f, 3f);
                SpaceCombatResult result = combat.Step(StepTime, player);
                combat.CopyRenderData(enemies, bullets);
                Check(result.Kills == 1 && result.SalvageValue == 7 && enemies.Count == 1 && enemies[0].Kind == 2, "Sweeps hit the nearest intersection, independent of spawn order.");
                Check(combat.KillValues.Count == 1 && combat.KillValues[0] == 7 && combat.BulletCount == 0, "One consumed bullet exposes one exact kill value.");
                combat.Step(StepTime, player);
                Check(combat.KillValues.Count == 0, "Per-step kill values are cleared before the next tick.");

                combat.Reset();
                combat.SpawnEnemy(new Vector2(-5f, -3f), 2f, 0f, 0.3f, 13);
                combat.SpawnBullet(new Vector2(-10f, -3f), Vector2.right, 600f, 3f);
                result = combat.Step(StepTime, player);
                Check(result.Kills == 1 && result.SalvageValue == 13, "Negative grid coordinates and fast projectiles are handled.");

                combat.Reset();
                combat.SpawnEnemy(new Vector2(5f, 0f), 2f, 0f, 2f, 5);
                combat.SpawnBullet(new Vector2(0f, 1.8f), Vector2.right, 600f, 3f);
                result = combat.Step(StepTime, player);
                Check(result.Kills == 1, "Broad-phase padding includes dynamically sized enemy circles.");

                combat.Reset();
                combat.SpawnEnemy(new Vector2(3f, 2f), 2f, 240f, 0.3f, 17);
                combat.SpawnBullet(Vector2.zero, Vector2.right, 360f, 3f);
                result = combat.Step(StepTime, new Vector2(3f, -20f));
                Check(result.Kills == 1 && result.SalvageValue == 17, "Relative sweeps catch an enemy crossing a bullet path during the step.");

                combat.Reset();
                combat.SpawnEnemy(new Vector2(3f, 0f), 2f, 0f, 0.3f, 19);
                combat.SpawnBullet(Vector2.zero, Vector2.right, 600f, 3f);
                combat.SpawnBullet(Vector2.zero, Vector2.right, 600f, 3f);
                result = combat.Step(StepTime, player);
                Check(result.Kills == 1 && result.SalvageValue == 19 && combat.KillValues.Count == 1, "Two same-step bullets cannot reward a dead target twice.");
                Check(combat.EnemyCount == 0 && combat.BulletCount == 1, "The second bullet continues after the first has killed the target.");

                combat.Reset();
                combat.SpawnEnemy(new Vector2(3f, 0f), 10f, 0f, 0.3f, 3);
                combat.SpawnBullet(Vector2.zero, Vector2.right, 600f, 4f);
                result = combat.Step(StepTime, player);
                combat.CopyRenderData(enemies, bullets);
                Check(result.Kills == 0 && result.SalvageValue == 0 && Mathf.Abs(enemies[0].HealthFraction - 0.6f) < 0.0001f, "Nonlethal hits update health without rewards.");
            }
        }

        private static void VerifyLifetimeAndLimits()
        {
            using (SpaceCombatWorld combat = new SpaceCombatWorld(2, 1))
            {
                Entity first = combat.SpawnEnemy(new Vector2(5f, 5f), 10f, 0f, 0.3f, 2);
                combat.SpawnEnemy(new Vector2(-5f, 5f), 10f, 0f, 0.3f, 2);
                Entity overflow = combat.SpawnEnemy(new Vector2(10f, 5f), 10f, 0f, 0.3f, 2);
                Check(first != Entity.Null && overflow == Entity.Null && combat.EnemyCount == 2, "Enemy capacity rejects extra spawns without creating entities.");
                combat.SpawnBullet(new Vector2(0f, -5f), Vector2.down, 2f, 1f, lifetime: StepTime * 0.5f);
                Entity bulletOverflow = combat.SpawnBullet(new Vector2(0f, -5f), Vector2.down, 2f, 1f);
                Check(bulletOverflow == Entity.Null && combat.BulletCount == 1, "Bullet capacity rejects extra spawns.");
                combat.Step(StepTime, Vector2.zero);
                Check(combat.BulletCount == 0, "Bullet lifetime removes the projectile.");
                combat.Reset();
                Check(combat.EnemyCount == 0 && combat.BulletCount == 0 && combat.KillValues.Count == 0, "Reset clears entities and reward records.");
                combat.SpawnEnemy(new Vector2(0.5f, 0f), 10f, 0f, 0.3f, 100);
                SpaceCombatResult result = combat.Step(StepTime, Vector2.zero);
                Check(result.PlayerDamage > 0f && result.Kills == 0 && result.SalvageValue == 0 && combat.EnemyCount == 0, "Contact damages the player and removes the enemy without a kill reward.");
                combat.SpawnEnemy(new Vector2(500f, 0f), 10f, 0f, 0.3f, 100);
                result = combat.Step(StepTime, Vector2.zero);
                Check(result.Kills == 0 && result.SalvageValue == 0 && combat.EnemyCount == 0, "Distance culling never rewards discarded entities.");
                combat.SpawnEnemy(new Vector2(5f, 0f), 10f, 0f, 0.3f, 3);
                result = combat.Step(0f, Vector2.zero);
                Check(combat.EnemyCount == 1 && result.Kills == 0, "A zero-duration step preserves state.");
            }
        }

        private static void VerifyScaleAndDisposal()
        {
            List<SpaceRenderItem> enemies = new List<SpaceRenderItem>(1200);
            List<SpaceRenderItem> bullets = new List<SpaceRenderItem>(128);
            SpaceCombatWorld combat = new SpaceCombatWorld();
            try
            {
                for (int i = 0; i < 1200; i++)
                {
                    Vector2 position = new Vector2(-28f + (i % 48) * 1.2f, -14f + (i / 48) * 1.2f);
                    combat.SpawnEnemy(position, 1000f, 0.2f, 0.25f, 1, i % 3);
                }
                for (int i = 0; i < 128; i++)
                {
                    combat.SpawnBullet(new Vector2(-30f, -14f + (i % 25) * 1.2f), Vector2.right, 20f, 1f);
                }
                Check(combat.EnemyCount == 1200 && combat.BulletCount == 128, "The smoke scenario contains 1200 real ECS enemies and 128 bullets.");
                for (int i = 0; i < 5; i++)
                {
                    combat.Step(StepTime, new Vector2(0f, -50f));
                }
                combat.CopyRenderData(enemies, bullets);
                Check(enemies.Count == combat.EnemyCount && bullets.Count == combat.BulletCount && enemies.Count == 1200, "Render snapshots cover all surviving entities without per-entity GameObjects.");
                Check(combat.LastGridCellCount > 0 && combat.LastCollisionChecks < 1200 * 128 / 4, "The populated grid substantially reduces narrow-phase candidates in the smoke scenario.");
                string otherName;
                using (SpaceCombatWorld other = new SpaceCombatWorld(1, 1))
                {
                    otherName = other.WorldName;
                    Check(other.EnemyCount == 0 && otherName != combat.WorldName, "Separate combat worlds have independent state.");
                }
            }
            finally
            {
                combat.Dispose();
            }
            combat.Dispose();
            Check(!combat.IsCreated && combat.EnemyCount == 0 && combat.BulletCount == 0, "Dispose is idempotent and releases the isolated world.");
            bool rejected = false;
            try
            {
                combat.Step(StepTime, Vector2.zero);
            }
            catch (ObjectDisposedException)
            {
                rejected = true;
            }
            Check(rejected, "Disposed worlds reject simulation calls.");
        }

        private static void VerifyExternalWorldDisposal()
        {
            using (SpaceCombatWorld combat = new SpaceCombatWorld(2, 2))
            {
                combat.SpawnEnemy(new Vector2(5f, 0f), 10f, 0f, 0.3f, 1);
                combat.SpawnBullet(Vector2.zero, Vector2.right, 20f, 1f);
                World externalWorld = null;
                foreach (World candidate in World.All)
                {
                    if (candidate.Name == combat.WorldName)
                    {
                        externalWorld = candidate;
                        break;
                    }
                }
                Check(externalWorld != null, "The isolated world can be found by its unique name for shutdown verification.");
                externalWorld.Dispose();
                Check(!combat.IsCreated && combat.EnemyCount == 0 && combat.BulletCount == 0,
                    "Externally disposed worlds expose safe zero counts without reading invalid queries.");
                bool rejected = false;
                try
                {
                    combat.Reset();
                }
                catch (ObjectDisposedException)
                {
                    rejected = true;
                }
                Check(rejected, "Reset rejects an externally disposed world.");
                combat.Dispose();
                combat.Dispose();
                Check(!combat.IsCreated, "Wrapper disposal remains safe after Unity has already released its world.");
            }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("[Space Combat] " + message);
            }
            checks++;
        }
    }
}
