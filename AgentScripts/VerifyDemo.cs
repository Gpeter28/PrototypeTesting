using System;
using UnityEngine;
using Peter28.Games.Prototype.SwarmDemo;

public static class VerifyDemo
{
    static void Require(bool value, string message)
    {
        if (!value)
        {
            throw new Exception("FAIL: " + message);
        }
    }

    static void Step(DemoGame game, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            foreach (var projectile in game.GetComponentsInChildren<Projectile>())
            {
                if (projectile.gameObject.activeSelf)
                {
                    projectile.Tick(.02f);
                }
            }
        }
    }

    public static string Main()
    {
        Require(UnityEditor.EditorApplication.isPlaying, "must be in Play mode");
        Require(ShotPattern.Angle(0, 3, 30) == -15 && ShotPattern.Angle(1, 3, 30) == 0 && ShotPattern.Angle(2, 3, 30) == 15, "symmetric spread");
        Require(ProjectileCollision.SegmentHit(Vector2.zero, new Vector2(10, 0), new Vector2(5, 0), .5f, out float t) && Mathf.Abs(t - .45f) < .001f, "swept hit catches fast projectile");
        Require(!ProjectileCollision.SegmentHit(Vector2.zero, new Vector2(10, 0), new Vector2(5, 2), .5f, out _), "near miss rejected");
        var game = UnityEngine.Object.FindAnyObjectByType<DemoGame>();
        game.StartRun();
        game.hud.Guide?.Cancel();
        game.enabled = false;
        game.Player.TestInvulnerable = true;
        game.Player.enabled = false;
        game.Player.GetComponent<WeaponController>().enabled = false;
        foreach (var projectile in game.GetComponentsInChildren<Projectile>())
        {
            if (projectile.gameObject.activeSelf)
            {
                projectile.Release(ProjectileReleaseReason.Cleared);
            }
        }

        foreach (var enemy in game.Enemies)
        {
            UnityEngine.Object.Destroy(enemy.gameObject);
        }

        game.Enemies.Clear();
        for (int i = 1; i <= 3; i++)
        {
            game.SpawnEnemy(new Vector2(i * 2, 0), 0).enabled = false;
        }

        int kills = game.Kills, spawned = game.Projectiles.TotalSpawned;
        var shot = new ProjectileContext(game.Player.transform, CombatTeam.Player, 100, 18, 1, 100, 2, 2, 0, new StraightTrajectory());
        game.ProjectileSpawner.Spawn(new SpawnRequest(Vector2.zero, Vector2.right, shot));
        Step(game, 35);
        Require(game.Kills - kills == 3, "pierce +2 hits exactly three enemies");
        Require(game.Projectiles.TotalSpawned - spawned == 3, "one split produces two nonrecursive children");
        Step(game, 35);
        Require(game.Projectiles.ActiveCount == 0, "expired projectiles returned to pool");
        var durable = game.SpawnEnemy(new Vector2(2, 0), 2);
        durable.enabled = false;
        var healthField = typeof(EnemyAgent).GetField("health", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        float initialHealth = (float)healthField.GetValue(durable);
        shot = new ProjectileContext(game.Player.transform, CombatTeam.Player, 1, 5, 1, 100, 3, 0, 0, new StraightTrajectory());
        game.ProjectileSpawner.Spawn(new SpawnRequest(Vector2.zero, Vector2.right, shot));
        Step(game, 35);
        Require(Mathf.Abs((float)healthField.GetValue(durable) - (initialHealth - 1)) < .01f, "one projectile damages overlapping target only once");
        Step(game, 25);
        Require(game.Projectiles.ActiveCount == 0, "reused projectile expires normally");
        var before = game.Weapon.Snapshot();
        float baseDamage = game.weaponDefinition.damage;
        game.Apply(UpgradeKind.Power);
        Require(before.Damage == baseDamage && game.weaponDefinition.damage == baseDamage && game.Weapon.Damage > before.Damage, "shot snapshot and shared weapon asset stay immutable");
        game.GainExperience(game.NextLevel);
        Require(game.Phase == RunPhase.Upgrade && Time.timeScale == 0 && game.Choices.Count == 3, "upgrade pauses and offers three choices");
        Require(game.Choices[0] != game.Choices[1] && game.Choices[1] != game.Choices[2] && game.Choices[0] != game.Choices[2], "unique upgrade choices");
        game.Choose(0);
        Require(game.Running && Time.timeScale == 1, "choosing resumes combat");
        game.TogglePause();
        Require(Time.timeScale == 0, "pause freezes time");
        game.TogglePause();
        Require(Time.timeScale == 1, "resume restores time");
        game.Player.TestInvulnerable = false;
        game.Player.Damage(100);
        Require(game.Phase == RunPhase.Lost, "player death ends run");
        game.End(true);
        Require(game.Phase == RunPhase.Won, "victory state");
        return "PASS: spread, swept collision, near miss, pierce, split cap, pool reuse, duplicate-hit guard, immutable snapshots, upgrade choices, pause/resume, defeat and victory.";
    }
}
