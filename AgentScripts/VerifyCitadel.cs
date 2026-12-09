using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Peter28.Games.Prototype.SwarmDemo;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

public static class VerifyCitadel
{
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new Exception("FAIL: " + message);
        }
    }

    private static async Task Until(Func<bool> condition)
    {
        for (int i = 0; i < 100; i++)
        {
            if (condition())
            {
                return;
            }
            await Task.Delay(50);
        }
        throw new Exception("Timed out waiting for camera travel.");
    }

    public static async Task<string> Main()
    {
        Require(EditorApplication.isPlaying, "Play mode required");
        var game = UnityEngine.Object.FindAnyObjectByType<DemoGame>();
        Require(game.Phase == RunPhase.Ready && game.battlefield && game.townVisit, "fresh citadel scene");
        Application.runInBackground = true;
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
        game.Player.TestInvulnerable = true;
        game.StartRun();
        game.hud.Guide?.Cancel();
        await Task.Delay(400);
        var camera = game.arenaCamera;
        Require(Mathf.Abs(camera.transform.position.x) < .01f, "fixed battle camera");
        var edge = camera.WorldToViewportPoint(new Vector3(-10.66667f, 0, 0));
        Require(Mathf.Abs(edge.x - .2f) < .002f, "gate occupies left twenty percent");
        for (int i = 0; i < 200; i++)
        {
            Require(game.battlefield.SpawnPosition().x > -10.6f, "enemies spawn outside city wall");
        }
        Require(game.battlefield.ClampPlayer(new Vector2(-99, 99)).x >= -9.7f, "player cannot cross city wall");
        ScreenCapture.CaptureScreenshot("G:/src/Unity6/PrototypeTesting/Temp/Citadel-battle.png");
        await Task.Delay(250);
        var gate = UnityEngine.Object.FindAnyObjectByType<CityGate>();
        var mouse = Mouse.current;
        Require(mouse != null, "mouse available for gate click");
        Vector2 originalPosition = mouse.position.ReadValue();
        try
        {
            Vector2 screen = camera.WorldToScreenPoint(gate.transform.position);
            InputSystem.QueueStateEvent(mouse, new MouseState
            {
                position = screen
            });
            await Task.Delay(100);
            InputSystem.QueueStateEvent(mouse, new MouseState
            {
                position = screen
            }.WithButton(MouseButton.Left));
            InputSystem.Update();
            var gateField = typeof(CityGate).GetField("clickArea", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var area = (BoxCollider2D)gateField.GetValue(gate);
            Require(area.OverlapPoint(camera.ScreenToWorldPoint(mouse.position.ReadValue())),
                "gate click overlap; screen=" + screen + ", mouse=" + mouse.position.ReadValue() + ", bounds=" + area.bounds);
            Require(mouse.leftButton.wasPressedThisFrame, "synthetic mouse press received");
            Require(!EventSystem.current.IsPointerOverGameObject(), "gate not covered by UI");
            gate.SendMessage("Update");
            await Until(() => game.Phase != RunPhase.Playing);
            InputSystem.QueueStateEvent(mouse, new MouseState
            {
                position = screen
            });
        }
        finally
        {
            InputSystem.QueueStateEvent(mouse, new MouseState
            {
                position = originalPosition
            });
        }
        Require(game.Phase == RunPhase.EnteringTown || game.Phase == RunPhase.Town, "click gate enters town");
        float elapsed = game.Elapsed;
        int health = game.Player.Health;
        int xp = game.Experience;
        int kills = game.Kills;
        var positions = game.Enemies.ToDictionary(enemy => enemy, enemy => enemy.Position);
        var bullets = UnityEngine.Object.FindObjectsByType<Projectile>()
            .Where(item => item.IsSpawned).ToDictionary(item => item, item => item.State.Age);
        var towers = UnityEngine.Object.FindObjectsByType<TowerWeapon>().ToDictionary(item => item, item => item.ShotsFired);
        var allies = game.supportDirector.Allies.ToDictionary(item => item, item => (item.Position, item.Health));
        Require(Time.timeScale == 0 && !game.Running, "entry immediately freezes battle");
        game.EnterTown();
        game.TogglePause();
        await Until(() => game.Phase == RunPhase.Town);
        await Task.Delay(350);
        Require(Mathf.Abs(camera.transform.position.x + 35.55556f) < .01f, "camera reached town on the left");
        Require(game.Elapsed == elapsed && game.Player.Health == health && game.Experience == xp && game.Kills == kills,
            "battle timer, health and progression frozen");
        Require(game.Enemies.Count == positions.Count && positions.All(pair => pair.Key.Position == pair.Value), "enemy positions and spawning frozen");
        Require(bullets.All(pair => pair.Key && pair.Key.IsSpawned && pair.Key.State.Age == pair.Value), "projectiles frozen");
        Require(towers.All(pair => pair.Key.ShotsFired == pair.Value), "tower fire frozen");
        Require(game.supportDirector.Allies.Count == allies.Count
            && allies.All(pair => pair.Key.Position == pair.Value.Position && pair.Key.Health == pair.Value.Health),
            "allied movement, health and camp spawning frozen");
        ScreenCapture.CaptureScreenshot("G:/src/Unity6/PrototypeTesting/Temp/Citadel-town.png");
        await Task.Delay(250);
        var button = game.hud.GetComponentsInChildren<Button>().Single(item => item.name == "Return to battle");
        var pointer = new PointerEventData(EventSystem.current);
        var rect = button.GetComponent<RectTransform>();
        pointer.position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Require(hits.Count > 0 && hits[0].gameObject == button.gameObject, "return button reachable");
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        Require(game.Phase == RunPhase.LeavingTown && Time.timeScale == 0, "return travel stays paused");
        game.ReturnToBattle();
        await Until(() => game.Running);
        await Task.Delay(250);
        Require(Time.timeScale == 1 && game.Elapsed > elapsed && Mathf.Abs(camera.transform.position.x) < .01f,
            "battle resumes after camera arrival");
        game.TogglePause();
        game.EnterTown();
        Require(game.Phase == RunPhase.Paused, "pause cannot be overridden by town entry");
        game.TogglePause();
        game.EnterTown();
        await Until(() => game.Phase == RunPhase.Town);
        game.ReturnToBattle();
        await Until(() => game.Running);
        Require(Time.timeScale == 1, "repeat visits resume correctly");
        game.TogglePause();
        return "PASS: synthetic gate click through input handler, 20/80 framing, bounded movement/spawns, frozen enemies/projectiles/towers/allies/time/progression, leftward camera travel, UI return click, resume and repeat visits.";
    }
}
