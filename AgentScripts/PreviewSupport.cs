using System;
using System.Linq;
using System.Threading.Tasks;
using Peter28.Games.Prototype.SwarmDemo;
using UnityEditor;
using UnityEngine;

public static class PreviewSupport
{
    public static async Task<string> Main()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<DemoGame>();
        if (!EditorApplication.isPlaying || game.Phase != RunPhase.Ready)
        {
            throw new Exception("Start from a fresh Play session.");
        }
        Application.runInBackground = true;
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
        game.Player.TestInvulnerable = true;
        game.StartRun();
        game.hud.Guide?.Cancel();
        foreach (var definition in game.upgrades.Where(item => item.supportPrefab))
        {
            if (game.Rank(definition.kind) == 0)
            {
                game.Apply(definition.kind);
            }
        }
        for (int i = 0; i < 20; i++)
        {
            game.SpawnEnemy(new Vector2(-3 + i % 5 * 3, -6 + i / 5 * 4), 2);
        }
        for (int i = 0; i < 18; i++)
        {
            if (game.Phase == RunPhase.Upgrade)
            {
                game.Choose(0);
            }
            await Task.Delay(100);
        }
        var towers = UnityEngine.Object.FindObjectsByType<TowerWeapon>();
        if (towers.Length < 3 || towers.Any(tower => tower.ShotsFired == 0))
        {
            throw new Exception("All tower types must fire during the preview.");
        }
        ScreenCapture.CaptureScreenshot("G:/src/Unity6/PrototypeTesting/Temp/Support-battle.png");
        await Task.Delay(250);
        if (game.Phase == RunPhase.Upgrade)
        {
            game.Choose(0);
        }
        game.OfferSupportCards();
        await Task.Delay(180);
        ScreenCapture.CaptureScreenshot("G:/src/Unity6/PrototypeTesting/Temp/Support-cards.png");
        await Task.Delay(180);
        return "PASS: arrow, cannon and lightning towers fired in live combat; allied army and support card previews captured.";
    }
}
