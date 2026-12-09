using System;
using System.Linq;
using System.Threading.Tasks;
using Peter28.Games.Prototype.SwarmDemo;
using TMPro;
using UnityEditor;
using UnityEngine;

public static class VerifyTmpHud
{
    private static void CheckText(DemoHud hud)
    {
        if (hud.GetComponentsInChildren<UnityEngine.UI.Text>(true).Length != 0)
        {
            throw new Exception("Legacy Text is still present.");
        }
        foreach (var text in hud.GetComponentsInChildren<TMP_Text>())
        {
            if (!text.font || !AssetDatabase.Contains(text.font) || !text.font.sourceFontFile)
            {
                throw new Exception("Missing persistent font on " + text.name);
            }
            text.ForceMeshUpdate();
            if (!string.IsNullOrWhiteSpace(text.text) && text.textInfo.characterInfo.Count(item => item.isVisible) == 0)
            {
                throw new Exception("No visible glyphs on " + text.name);
            }
            foreach (char character in text.text.Where(item => !char.IsWhiteSpace(item)))
            {
                if (!text.font.HasCharacter(character))
                {
                    throw new Exception("Missing glyph: " + character + " on " + text.name);
                }
            }
        }
    }

    public static async Task<string> Main()
    {
        if (!EditorApplication.isPlaying)
        {
            throw new Exception("Play mode required.");
        }
        Application.runInBackground = true;
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
        var game = UnityEngine.Object.FindAnyObjectByType<DemoGame>();
        if (game.Phase != RunPhase.Ready)
        {
            throw new Exception("Fresh Ready session required.");
        }
        await Task.Delay(300);
        CheckText(game.hud);
        ScreenCapture.CaptureScreenshot("G:/src/Unity6/PrototypeTesting/Temp/TmpHud-start.png");
        await Task.Delay(300);
        game.enabled = false;
        game.Player.enabled = false;
        game.Player.GetComponent<WeaponController>().enabled = false;
        game.StartRun();
        game.hud.Guide?.Cancel();
        game.GainExperience(game.NextLevel);
        game.hud.Refresh();
        await Task.Delay(300);
        CheckText(game.hud);
        ScreenCapture.CaptureScreenshot("G:/src/Unity6/PrototypeTesting/Temp/TmpHud-upgrade.png");
        await Task.Delay(300);
        return "PASS: no legacy Text, persistent project font, Chinese glyph coverage and visible TMP meshes in start/upgrade panels.";
    }
}
