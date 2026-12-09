using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Peter28.Games.Prototype.SwarmDemo;
using UnityEditor;
using UnityEngine;

public static class VerifySupport
{
    private static void Require(bool value, string reason)
    {
        if (!value)
        {
            throw new Exception("FAIL: " + reason);
        }
    }

    private static float Health(EnemyAgent enemy)
    {
        return (float)typeof(EnemyAgent).GetField("health", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(enemy);
    }

    private static void ClearEnemies(DemoGame game)
    {
        foreach (var enemy in game.Enemies.ToArray())
        {
            UnityEngine.Object.DestroyImmediate(enemy.gameObject);
        }
        game.Enemies.Clear();
        foreach (var projectile in UnityEngine.Object.FindObjectsByType<Projectile>())
        {
            projectile.Release(ProjectileReleaseReason.Cleared);
        }
    }

    private static EnemyAgent Enemy(DemoGame game, Vector2 at)
    {
        var enemy = game.SpawnEnemy(at, 2);
        enemy.enabled = false;
        return enemy;
    }

    public static async Task<string> Main()
    {
        Require(EditorApplication.isPlaying, "Play mode required");
        var game = UnityEngine.Object.FindAnyObjectByType<DemoGame>();
        Require(game.Phase == RunPhase.Ready, "fresh scene required");
        var support = game.supportDirector;
        Require(support && support.TowerCount == 1 && support.CampCount == 1, "one starting tower and camp");
        Require(game.Rank(UpgradeKind.ArrowTower) == 1 && game.Rank(UpgradeKind.InfantryCamp) == 1, "starting supports count toward caps");
        Require(support.Allies.Count == 0, "no troops before start");
        Application.runInBackground = true;
        game.enabled = false;
        game.Player.enabled = false;
        game.Player.TestInvulnerable = true;
        game.Player.GetComponent<WeaponController>().enabled = false;
        game.StartRun();
        game.hud.Guide?.Cancel();
        ClearEnemies(game);
        await Task.Delay(180);
        Require(support.Allies.Count == 3, "starting infantry camp sends three units");
        foreach (var tower in UnityEngine.Object.FindObjectsByType<TowerWeapon>())
        {
            tower.enabled = false;
        }
        foreach (var camp in UnityEngine.Object.FindObjectsByType<CampSpawner>())
        {
            camp.enabled = false;
        }
        foreach (var ally in support.Allies)
        {
            ally.enabled = false;
        }

        var cannon = game.Weapon.Definition(UpgradeKind.CannonTower);
        var primary = Enemy(game, Vector2.zero);
        var neighbor = Enemy(game, new Vector2(.7f, 1));
        var outside = Enemy(game, new Vector2(6, 0));
        SupportAttack.Fire(game, cannon, game.Player.transform, new Vector2(-4, 0), primary);
        var shell = UnityEngine.Object.FindObjectsByType<Projectile>().Single(item => item.IsSpawned);
        Require(shell.Context.BlastRadius == cannon.areaRadius && shell.Context.Generation == 1 && shell.Context.FollowUpCount == 0,
            "cannon snapshot isolated from player upgrades");
        shell.Tick(.5f);
        Require(Mathf.Approximately(Health(primary), 65 - cannon.supportDamage), "direct target damaged exactly once");
        Require(Mathf.Approximately(Health(neighbor), 65 - cannon.supportDamage) && Health(outside) == 65, "splash hits neighbor but respects radius");

        ClearEnemies(game);
        var lightning = game.Weapon.Definition(UpgradeKind.LightningTower);
        var chain = new EnemyAgent[5];
        for (int i = 0; i < chain.Length; i++)
        {
            chain[i] = Enemy(game, new Vector2(i * 2, 0));
        }
        int hits = ChainLightningAttack.Fire(game, lightning, new Vector2(-2, 0), chain[0]);
        Require(hits == 4 && Health(chain[4]) == 65, "lightning target cap");
        for (int i = 0; i < 4; i++)
        {
            float expected = 65 - lightning.supportDamage * Mathf.Pow(lightning.chainDamageMultiplier, i);
            Require(Mathf.Abs(Health(chain[i]) - expected) < .001f, "lightning hits each target once with attenuation");
        }
        ClearEnemies(game);
        var lone = Enemy(game, Vector2.zero);
        var remote = Enemy(game, new Vector2(10, 0));
        Require(ChainLightningAttack.Fire(game, lightning, Vector2.left, lone) == 1 && Health(remote) == 65, "lightning bounce range");
        ClearEnemies(game);

        var copies = new UpgradeDefinition[3];
        var temporary = new SupportBuilding[3];
        UpgradeKind[] kinds =
        {
            UpgradeKind.InfantryCamp,
            UpgradeKind.ArcherCamp,
            UpgradeKind.GeneralCamp
        };
        try
        {
            for (int i = 0; i < kinds.Length; i++)
            {
                copies[i] = UnityEngine.Object.Instantiate(game.Weapon.Definition(kinds[i]));
                copies[i].spawnInterval = .12f;
                temporary[i] = UnityEngine.Object.Instantiate(copies[i].supportPrefab, new Vector3(-8, i * 3 - 3, 0), Quaternion.identity, game.actorRoot);
                temporary[i].Initialize(game, copies[i]);
            }
            await Task.Delay(550);
            for (int i = 0; i < kinds.Length; i++)
            {
                Require(temporary[i].GetComponent<CampSpawner>().LivingCount == copies[i].maxUnits, "camp respects concurrent unit cap");
            }
            var general = support.Allies.Single(item => item.Kind == UpgradeKind.GeneralCamp);
            general.TakeDamage(9999);
            await Task.Delay(250);
            Require(support.Allies.Count(item => item.Kind == UpgradeKind.GeneralCamp) == 1, "one general replenished after death");
            var soldier = support.Allies.First(item => item.Kind == UpgradeKind.InfantryCamp);
            soldier.transform.position = new Vector2(5, 0);
            soldier.enabled = false;
            float health = soldier.Health;
            var attacker = Enemy(game, new Vector2(5.05f, 0));
            attacker.enabled = true;
            await Task.Delay(180);
            Require(soldier.Health < health, "enemies attack nearby allied infantry");
            ClearEnemies(game);

            var positions = support.Allies.ToDictionary(unit => unit, unit => unit.Position);
            int count = support.Allies.Count;
            game.EnterTown();
            await Task.Delay(1100);
            Require(game.Phase == RunPhase.Town && support.Allies.Count == count && positions.All(pair => pair.Key.Position == pair.Value),
                "town freezes troops and camps");
            game.ReturnToBattle();
            await Task.Delay(1100);
            Require(game.Running && Time.timeScale == 1, "support battle resumes");
        }
        finally
        {
            foreach (var building in temporary)
            {
                if (building)
                {
                    UnityEngine.Object.DestroyImmediate(building.gameObject);
                }
            }
            foreach (var unit in support.Allies.ToArray())
            {
                UnityEngine.Object.DestroyImmediate(unit.gameObject);
            }
            support.Allies.Clear();
            foreach (var copy in copies)
            {
                if (copy)
                {
                    UnityEngine.Object.DestroyImmediate(copy);
                }
            }
        }
        int level = game.Level;
        int xp = game.Experience;
        game.OfferSupportCards();
        Require(game.Phase == RunPhase.Upgrade && game.Choices.Count == 3 && game.Choices.All(item => item.supportPrefab), "F2 offers three support cards");
        var chosen = game.Choices[0];
        int previous = game.Rank(chosen.kind);
        game.Choose(0);
        Require(game.Rank(chosen.kind) == previous + 1 && game.Level == level && game.Experience == xp, "support card builds without consuming level or XP");
        foreach (var definition in game.upgrades.Where(item => item.supportPrefab))
        {
            while (game.CanOffer(definition.kind))
            {
                game.Apply(definition.kind);
            }
            Require(game.Rank(definition.kind) == definition.maxRank, "support construction cap");
        }
        Require(support.TowerCount == 6 && support.CampCount == 8 && support.CampCount == support.CampCapacity,
            "all six support types fill the tower positions and the eight camp berths");
        game.OfferSupportCards();
        Require(game.Running, "exhausted support pool does not freeze game");
        game.TogglePause();
        return "PASS: default arrow/infantry, cannon AOE, chain lightning cap/range/attenuation, wave counts/caps, general replenishment, allied damage, town freeze/resume, support cards and full deployment caps.";
    }
}
