using System;
using UnityEngine;
using Peter28.Games.Prototype.SwarmDemo;

public static class VerifyProjectileArchitecture
{
    static void Require(bool value, string message)
    {
        if (!value)
        {
            throw new Exception("FAIL: " + message);
        }
    }

    public static string Main()
    {
        Require(UnityEditor.EditorApplication.isPlaying, "Play mode required");
        var game = UnityEngine.Object.FindAnyObjectByType<DemoGame>();
        game.StartRun();
        game.enabled = false;
        game.Player.GetComponent<WeaponController>().enabled = false;
        game.Player.enabled = false;
        foreach (var p in game.GetComponentsInChildren<Projectile>())
        {
            p.Release(ProjectileReleaseReason.Cleared);
        }

        foreach (var enemy in game.Enemies)
        {
            UnityEngine.Object.Destroy(enemy.gameObject);
        }

        game.Enemies.Clear();
        var context = new ProjectileContext(game.Player.transform, CombatTeam.Player, 10, 10, 10, 1, 2, 2, 0, new StraightTrajectory());
        var a = game.ProjectileSpawner.Spawn(new SpawnRequest(Vector2.zero, Vector2.right, context, 123));
        var b = game.ProjectileSpawner.Spawn(new SpawnRequest(Vector2.zero, Vector2.up, context));
        a.State.SplitTriggered = true;
        a.State.RemainingPierce = 0;
        Require(!b.State.SplitTriggered && b.State.RemainingPierce == 2 && !b.State.HitTargets.Contains(123), "independent state for shared context");
        a.Tick(.5f);
        Require(!a.IsSpawned && a.LastReleaseReason == ProjectileReleaseReason.DistanceReached && Mathf.Abs(a.State.Distance - 1) < .0001f && Mathf.Abs(a.State.Position.x - 1) < .0001f, "distance clipping and release reason");
        int active = game.Projectiles.ActiveCount;
        a.Release(ProjectileReleaseReason.Cleared);
        Require(game.Projectiles.ActiveCount == active, "double return cannot corrupt pool");
        var reused = game.ProjectileSpawner.Spawn(new SpawnRequest(new Vector2(3, 4), Vector2.up, context));
        Require(reused == a && reused.State.Age == 0 && reused.State.Distance == 0 && !reused.State.SplitTriggered && reused.State.RemainingPierce == 2 && reused.State.HitTargets.Count == 0 && reused.State.Origin == new Vector2(3, 4) && reused.State.InitialDirection == Vector2.up && reused.LastReleaseReason == null, "all mutable state reset on reuse");
        reused.Release(ProjectileReleaseReason.Cleared);
        b.Release(ProjectileReleaseReason.Cleared);
        var timed = new ProjectileContext(null, CombatTeam.Player, 1, 0, .1f, 10, 0, 0, 0, new StraightTrajectory());
        var timer = game.ProjectileSpawner.Spawn(new SpawnRequest(Vector2.zero, Vector2.right, timed));
        timer.Tick(.2f);
        Require(timer.LastReleaseReason == ProjectileReleaseReason.LifetimeExpired, "stationary projectile expires by lifetime");
        var template = ScriptableObject.CreateInstance<SineTrajectoryTemplate>();
        try
        {
            template.amplitude = 2;
            template.frequency = 1;
            var trajectory = template.CreateTrajectory();
            template.amplitude = 99;
            var sineContext = new ProjectileContext(null, CombatTeam.Player, 1, 1, 10, 2, 0, 0, 0, trajectory);
            var state = new ProjectileState();
            state.Reset(new SpawnRequest(Vector2.zero, Vector2.right, sineContext));
            Vector2 quarter = trajectory.NextPosition(sineContext, state, .25f);
            Require(Mathf.Abs(quarter.y - 2) < .001f, "trajectory snapshots survive template changes");
            var sine = game.ProjectileSpawner.Spawn(new SpawnRequest(Vector2.zero, Vector2.right, sineContext));
            sine.Tick(1);
            Require(sine.LastReleaseReason == ProjectileReleaseReason.DistanceReached && Mathf.Abs(sine.State.Distance - 2) < .001f && sine.State.Position.magnitude < sine.State.Distance, "curved range uses cumulative path length");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(template);
        }

        var enemyTarget = game.SpawnEnemy(new Vector2(1, 0), 0);
        enemyTarget.enabled = false;
        var friendly = new ProjectileContext(null, CombatTeam.Enemy, 1000, 10, 1, 5, 0, 0, 0, new StraightTrajectory());
        var filtered = game.ProjectileSpawner.Spawn(new SpawnRequest(Vector2.zero, Vector2.right, friendly));
        filtered.Tick(.3f);
        Require(enemyTarget.Alive && filtered.State.HitTargets.Count == 0, "same-team filtering");
        filtered.Release(ProjectileReleaseReason.Cleared);
        var parent = new ProjectileContext(game.Player.transform, CombatTeam.Player, 1, 10, 1, 5, 2, 2, 0, new StraightTrajectory());
        int total = game.Projectiles.TotalSpawned;
        var original = game.ProjectileSpawner.Spawn(new SpawnRequest(Vector2.zero, Vector2.right, parent));
        original.Tick(.12f);
        int children = 0;
        foreach (var p in game.GetComponentsInChildren<Projectile>())
        {
            if (p.Context.Generation != 1)
            {
                continue;
            }

            children++;
            Require(p.Context.Owner == parent.Owner && p.Context.Team == parent.Team && p.Context.Damage == .5f && p.Context.Pierce == 0 && p.Context.SplitCount == 0 && p.State.HitTargets.Contains(enemyTarget.SpawnId), "split inheritance and excluded target");
        }

        Require(children == 2 && game.Projectiles.TotalSpawned - total == 3, "one split request per original");
        foreach (var p in game.GetComponentsInChildren<Projectile>())
        {
            p.Release(ProjectileReleaseReason.Cleared);
        }

        Require(game.Projectiles.ActiveCount == 0, "cleanup leaves no rented projectiles");
        return "PASS: independent state, range clipping, duplicate return, full reset, lifetime, trajectory snapshot, curved distance, team filter, split inheritance, cleanup.";
    }
}
