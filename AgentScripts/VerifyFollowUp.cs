using System;
using UnityEngine;
using SwarmDemo;

public static class VerifyFollowUp
{
    static void Require(bool value, string message)
    {
        if (!value)
        {
            throw new Exception("FAIL: " + message);
        }
    }

    static float Health(EnemyAgent enemy)
    {
        return (float)typeof(EnemyAgent).GetField("health", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(enemy);
    }

    public static string Main()
    {
        Require(UnityEditor.EditorApplication.isPlaying, "Play mode required");
        var game = UnityEngine.Object.FindAnyObjectByType<DemoGame>();
        game.StartRun();
        game.enabled = false;
        game.Player.enabled = false;
        game.Player.GetComponent<WeaponController>().enabled = false;
        foreach (var p in game.GetComponentsInChildren<Projectile>())
        {
            p.Release(ProjectileReleaseReason.Cleared);
        }

        foreach (var e in game.Enemies)
        {
            UnityEngine.Object.Destroy(e.gameObject);
        }

        game.Enemies.Clear();
        var source = game.SpawnEnemy(new Vector2(1, 0), 0);
        source.enabled = false;
        var nearest = game.SpawnEnemy(new Vector2(1, 2), 2);
        nearest.enabled = false;
        var far = game.SpawnEnemy(new Vector2(5, 4), 2);
        far.enabled = false;
        float initial = Health(nearest);
        int total = game.Projectiles.TotalSpawned;
        var context = new ProjectileContext(game.Player.transform, CombatTeam.Player, 1, 10, 2, 20, 0, 0, 0, new StraightTrajectory(), followUpCount: 2, followUpDamage: 7);
        var original = game.ProjectileSpawner.Spawn(new SpawnRequest(Vector2.zero, Vector2.right, context));
        original.Tick(.06f);
        Require(!original.IsSpawned && game.Projectiles.TotalSpawned - total == 3, "hit generates exactly two follow-up bullets");
        foreach (var p in game.GetComponentsInChildren<Projectile>())
        {
            Require(p.Context.Generation == 1 && p.Context.FollowUpCount == 0 && p.Context.SplitCount == 0 && p.Context.Pierce == 0 && p.Context.Damage == 7 && p.State.HitTargets.Contains(source.SpawnId), "child inheritance excludes recursive effects and original target");
            Require(Vector2.Dot(p.State.Direction, (nearest.Position - p.State.Position).normalized) > .999f, "aims at nearest other enemy");
        }

        for (int i = 0; i < 40; i++)
        {
            foreach (var p in game.GetComponentsInChildren<Projectile>())
            {
                p.Tick(.02f);
            }
        }

        Require(Mathf.Abs(Health(nearest) - (initial - 14)) < .001f, "two bullets apply independent damage");
        Require(game.Projectiles.TotalSpawned - total == 3, "follow-up hits cannot chain recursively");
        Require(FollowUpTargetFinder.FindNearest(game.Enemies, source.Position, .1f, CombatTeam.Player, source.SpawnId) == null, "out-of-range targets excluded");
        Require(FollowUpTargetFinder.FindNearest(game.Enemies, source.Position, 100, CombatTeam.Enemy, source.SpawnId) == null, "allied targets excluded");
        var effect = new FollowUpOnHit(game, game.ProjectileSpawner);
        var hit = new HitContext(source, source.Position, Vector2.right, context);
        var result = source.Hit(10000, Vector2.zero);
        total = game.Projectiles.TotalSpawned;
        effect.OnHit(hit, new ProjectileState(), result);
        Require(result.Killed && game.Projectiles.TotalSpawned - total == 2, "killing hit still triggers follow-up");
        foreach (var p in game.GetComponentsInChildren<Projectile>())
        {
            p.Release(ProjectileReleaseReason.Cleared);
        }

        nearest.Hit(10000, Vector2.zero);
        far.Hit(10000, Vector2.zero);
        total = game.Projectiles.TotalSpawned;
        effect.OnHit(hit, new ProjectileState(), result);
        Require(game.Projectiles.TotalSpawned == total, "no valid target produces no bullets");
        for (int i = 1; i <= 3; i++)
        {
            game.SpawnEnemy(new Vector2(i * 2, 0), 0).enabled = false;
        }

        var combined = new ProjectileContext(game.Player.transform, CombatTeam.Player, 0, 10, 2, 20, 2, 2, 0, new StraightTrajectory(), followUpCount: 2, followUpDamage: 0);
        total = game.Projectiles.TotalSpawned;
        var piercing = game.ProjectileSpawner.Spawn(new SpawnRequest(Vector2.zero, Vector2.right, combined));
        piercing.Tick(.7f);
        Require(piercing.State.HitTargets.Count == 3 && game.Projectiles.TotalSpawned - total == 9, "three piercing hits produce six follow-ups plus one two-bullet split");
        foreach (var p in game.GetComponentsInChildren<Projectile>())
        {
            p.Release(ProjectileReleaseReason.Cleared);
        }

        Require(!game.CanOffer(UpgradeKind.FollowUpPower), "damage upgrade gated until unlock");
        game.Apply(UpgradeKind.FollowUpCount);
        Require(game.CanOffer(UpgradeKind.FollowUpPower), "damage upgrade offered after unlock");
        var snapshot = game.Weapon.Snapshot();
        game.Apply(UpgradeKind.FollowUpPower);
        Require(game.Weapon.FollowUpCount == 1 && game.Weapon.FollowUpDamage == 10.5f && snapshot.FollowUpDamage == 7 && snapshot.FollowUpCount == 1, "damage rank and immutable snapshot");
        float damage = game.Weapon.FollowUpDamage;
        game.Apply(UpgradeKind.FollowUpCount);
        game.Apply(UpgradeKind.Power);
        Require(game.Weapon.FollowUpCount == 2 && game.Weapon.FollowUpDamage == damage, "count and main damage do not alter follow-up damage");
        for (int i = 0; i < 12; i++)
        {
            game.Apply(UpgradeKind.FollowUpCount);
            game.Apply(UpgradeKind.FollowUpPower);
        }

        Require(game.Weapon.FollowUpCount == 5 && game.Weapon.FollowUpPower == 8 && !game.CanOffer(UpgradeKind.FollowUpCount) && !game.CanOffer(UpgradeKind.FollowUpPower), "rank caps enforced");
        return "PASS: hit spawn count, nearest targeting, damage, inheritance, no recursion, range/team filters, killing hit, no target, independent upgrades, snapshots and caps.";
    }
}
