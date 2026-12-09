using global::System;
using Peter28.Games.Prototype.SwarmDemo;
using Peter28.System.OrbitRogue;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Peter28.System.SkillSystem
{
    public static class SkillGameChecks
    {
        public static string VerifyCitadel()
        {
            Require(EditorApplication.isPlaying, "Enter Play Mode in the Citadel scene.");
            DemoGame game = Object.FindAnyObjectByType<DemoGame>();
            Require(game != null && game.battlefield != null, "The Citadel battlefield is required.");
            if (game.Phase == RunPhase.Ready)
            {
                game.StartRun();
            }
            Require(game.Running, "The Citadel battle must be running.");
            UpgradeDefinition camp = Array.Find(game.upgrades, item => item != null && item.kind == UpgradeKind.GeneralCamp);
            Require(camp != null && camp.unitPrefab != null, "The scene must reference the General Camp and its unit prefab.");
            Vector2 origin = new Vector2(200f, 200f);
            EnemyAgent enemy = game.SpawnEnemy(origin + Vector2.right, 2);
            AllyAgent general = null;
            try
            {
                general = Object.Instantiate(camp.unitPrefab, origin, Quaternion.identity, game.actorRoot);
                general.Initialize(game, camp, origin);
                Require(enemy.GetComponent<CircleCollider2D>() != null, "The heavy raider prefab needs its 2D hurtbox.");
                SkillCaster caster = general.GetComponent<SkillCaster>();
                Require(caster != null && caster.Skill != null && caster.Skill.name == "CitadelHammer" && caster.Space == SkillSpace.TwoD, "The general prefab must bind CitadelHammer in 2D.");
                float health = enemy.Health;
                // Use the general's normal target acquisition and attack entry, then advance its manual clock synchronously.
                general.SendMessage("Update", SendMessageOptions.RequireReceiver);
                VerifyAttack(caster, () => enemy.Health, health, 6, 30f);
                caster.Cast();
                general.enabled = false;
                caster.Tick(1f);
                Require(!caster.IsPlaying && Mathf.Approximately(enemy.Health, health - 30f), "Disabling the general must cancel its pending hammer hit.");
                return $"CitadelHammer: frame 6, one hit, heavy raider HP {health:0.##} -> {enemy.Health:0.##}; disabling the general cancelled the next attack.";
            }
            finally
            {
                if (general != null)
                {
                    Object.DestroyImmediate(general.gameObject);
                }
                game.Enemies.Remove(enemy);
                Object.DestroyImmediate(enemy.gameObject);
            }
        }

        public static string VerifyOrbit()
        {
            Require(EditorApplication.isPlaying, "Enter Play Mode in OrbitRogue.");
            OrbitGame game = Object.FindAnyObjectByType<OrbitGame>();
            Require(game != null && game.IsRunning && game.Enemies.Count > 0, "Run this check during an active OrbitRogue wave.");
            OrbitPlayer player = game.Player;
            Require(player != null && player.isActiveAndEnabled && player.MeleeSkill != null && player.MeleeSkill.name == "OrbitSlash", "The active scene player must bind OrbitSlash.");
            SkillCaster caster = player.GetComponent<SkillCaster>();
            Require(caster == null || !caster.IsPlaying, "Finish the current player attack before running the check.");
            Vector3 originalPosition = player.transform.position;
            int originalDamage = player.Damage;
            Vector3 origin = new Vector3(200f, originalPosition.y, 200f);
            // Use an exact copy of the wave's guardian so the check can leave the live wave's health and knockback intact.
            OrbitEnemy target = Object.Instantiate(game.Enemies[0], origin + Vector3.right * 1.35f, Quaternion.identity);
            try
            {
                Require(target.GetComponent<CharacterController>() != null, "The guardian must have its gameplay CharacterController.");
                target.Health = 100;
                game.Enemies.Add(target);
                player.transform.position = origin;
                player.Damage = 25;
                player.Strike(Vector3.right);
                caster = player.GetComponent<SkillCaster>();
                Require(caster != null && caster.Space == SkillSpace.ThreeD, "Strike must start the 3D scene player's caster.");
                VerifyAttack(caster, () => target.Health, 100f, 3, 25f);
                player.Damage += 12;
                player.Strike(Vector3.right);
                VerifyAttack(caster, () => target.Health, 75f, 3, 37f);
                player.Strike(Vector3.right);
                player.enabled = false;
                caster.Tick(1f);
                Require(!caster.IsPlaying && target.Health == 38, "Disabling the player must cancel the pending slash.");
                return "OrbitSlash: frame 3, one hit per cast, guardian HP 100 -> 75 -> 38 with +12 damage; disabling the player cancelled the next attack.";
            }
            finally
            {
                if (caster != null)
                {
                    caster.Cancel();
                }
                player.Damage = originalDamage;
                player.transform.position = originalPosition;
                player.enabled = true;
                game.Enemies.Remove(target);
                Object.DestroyImmediate(target.gameObject);
                Physics.SyncTransforms();
            }
        }

        private static void VerifyAttack(SkillCaster caster, Func<float> health, float initialHealth, int hitFrame, float damage)
        {
            Require(caster.IsPlaying && Mathf.Approximately(health(), initialHealth), "The attack must start without applying immediate damage.");
            Require(caster.Skill.FramesPerSecond == 30, "The reference skill should run at 30 FPS.");
            int occurrences = 0;
            void CountHit(SkillHitFrame hit, Vector3 center)
            {
                Require(hit.Frame == hitFrame, "The strike fired on an unexpected authored frame.");
                occurrences++;
            }
            caster.HitFrameReached += CountHit;
            try
            {
                caster.Tick((hitFrame - 1) / 30f);
                Require(occurrences == 0 && Mathf.Approximately(health(), initialHealth), "The target took damage during windup.");
                caster.Tick(1f / 30f);
                float expected = initialHealth - damage;
                Require(occurrences == 1 && Mathf.Approximately(health(), expected), "The hit frame must apply its damage once to the target.");
                caster.Tick(1f);
                caster.Tick(1f);
                Require(!caster.IsPlaying && occurrences == 1 && Mathf.Approximately(health(), expected), "The attack must finish without repeating its damage.");
            }
            finally
            {
                caster.HitFrameReached -= CountHit;
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
