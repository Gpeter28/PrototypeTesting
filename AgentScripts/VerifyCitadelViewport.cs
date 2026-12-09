using System;
using System.Reflection;
using System.Threading.Tasks;
using Peter28.Games.Prototype.SwarmDemo;
using UnityEditor;
using UnityEngine;

public static class VerifyCitadelViewport
{
    public static async Task<string> Main()
    {
        if (!EditorApplication.isPlaying)
        {
            throw new Exception("Play mode required.");
        }
        var viewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var view = EditorWindow.GetWindow(viewType);
        var property = viewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        int original = (int)property.GetValue(view);
        try
        {
            int[] sizes =
            {
                2,
                7
            };
            foreach (int index in sizes)
            {
                property.SetValue(view, index);
                view.Focus();
                view.Repaint();
                await Task.Delay(450);
                var game = UnityEngine.Object.FindAnyObjectByType<DemoGame>();
                var viewport = game.arenaCamera.pixelRect;
                var board = (RectTransform)game.hud.transform.Find("Layout 1280x720");
                var corners = new Vector3[4];
                board.GetWorldCorners(corners);
                if (Mathf.Abs(corners[0].x - viewport.xMin) > 2 || Mathf.Abs(corners[0].y - viewport.yMin) > 2
                    || Mathf.Abs(corners[2].x - viewport.xMax) > 2 || Mathf.Abs(corners[2].y - viewport.yMax) > 2)
                {
                    throw new Exception($"HUD corners {corners[0]} and {corners[2]} do not align with camera {viewport} at {Screen.width}x{Screen.height}.");
                }
                var edge = game.arenaCamera.WorldToViewportPoint(new Vector3(-10.66667f, 0, 0));
                if (Mathf.Abs(edge.x - .2f) > .002f)
                {
                    throw new Exception("Gate ratio changed with window size.");
                }
            }
        }
        finally
        {
            property.SetValue(view, original);
            view.Repaint();
        }
        return "PASS: 16:10 and portrait layouts preserve 16:9 content, HUD alignment and 20/80 gate framing; original view restored.";
    }
}
