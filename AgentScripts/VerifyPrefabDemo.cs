using TMPro;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Peter28.Games.Prototype.SwarmDemo;

public static class VerifyPrefabDemo
{
    private static void Require(bool value, string message)
    {
        if (!value)
        {
            throw new Exception("FAIL: " + message);
        }
    }

    private static T Reference<T>(UnityEngine.Object owner, string field) where T : UnityEngine.Object
    {
        return new SerializedObject(owner).FindProperty(field).objectReferenceValue as T;
    }

    private static async Task Click(Button button)
    {
        await Task.Delay(150);
        Canvas.ForceUpdateCanvases();
        var rect = button.GetComponent<RectTransform>();
        var data = new PointerEventData(EventSystem.current);
        data.position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        data.button = PointerEventData.InputButton.Left;
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        Require(hits.Count > 0 && hits[0].gameObject == button.gameObject, "button is reachable by UI raycast");
        ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
    }

    public static async Task<string> Main()
    {
        Require(EditorApplication.isPlaying, "Play mode required");
        Application.runInBackground = true;
        var game = UnityEngine.Object.FindAnyObjectByType<DemoGame>();
        Require(game && game.Phase == RunPhase.Ready, "fresh Play session required");
        Require(PrefabUtility.IsPartOfPrefabAsset(game.playerPrefab)
            && PrefabUtility.IsPartOfPrefabAsset(game.projectilePrefab)
            && PrefabUtility.IsPartOfPrefabAsset(game.impactPrefab)
            && PrefabUtility.IsPartOfPrefabAsset(game.experiencePrefab), "world references are actual prefab assets");
        Require(game.enemyPrefabs.Length == 3 && game.enemyPrefabs.All(PrefabUtility.IsPartOfPrefabAsset), "three enemy prefabs");
        Require(game.upgrades.Length == 15 && game.upgrades.Select(item => item.kind).Distinct().Count() == 15
            && game.upgrades.All(AssetDatabase.Contains), "fifteen distinct persistent upgrade assets");
        Require(game.hud.GetComponent<Canvas>() && game.hud.GetComponentsInChildren<TMP_Text>(true).Length > 20,
            "HUD contains editable Canvas text objects");
        Require(typeof(DemoHud).GetMethod("OnGUI", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) == null,
            "HUD has no immediate-mode drawing");

        game.hud.Refresh();
        await Click(Reference<Button>(game.hud, "startButton"));
        Require(game.Running, "start button starts gameplay");
        game.hud.Guide?.Cancel();
        game.enabled = false;
        game.Player.GetComponent<WeaponController>().enabled = false;
        game.Player.enabled = false;
        game.GainExperience(game.NextLevel);
        game.hud.Refresh();
        Require(game.Phase == RunPhase.Upgrade && Time.timeScale == 0, "upgrade pauses gameplay");
        var card = game.hud.GetComponentsInChildren<UpgradeCardView>().First();
        var selected = game.Choices[0];
        Require(Reference<TMP_Text>(card, "description").text == selected.GetDescription(), "card text comes from asset");
        Require(Reference<Image>(card, "icon").sprite == selected.icon, "card icon comes from asset");
        int rank = game.Rank(selected.kind);
        await Click(Reference<Button>(card, "button"));
        Require(game.Running && (selected.repeatable || game.Rank(selected.kind) == rank + 1), "card click applies asset upgrade");
        game.TogglePause();
        game.hud.Refresh();
        await Click(Reference<Button>(game.hud, "resumeButton"));
        Require(game.Running && Time.timeScale == 1, "resume button unpauses");
        game.End(true);
        game.hud.Refresh();
        Require(Reference<GameObject>(game.hud, "resultPanel").activeSelf, "result panel activates");

        var copies = game.upgrades.Select(UnityEngine.Object.Instantiate).ToArray();
        try
        {
            var multi = copies.First(item => item.kind == UpgradeKind.Multishot);
            var split = copies.First(item => item.kind == UpgradeKind.Split);
            var follow = copies.First(item => item.kind == UpgradeKind.FollowUpPower);
            multi.valuePerRank = 4;
            multi.spreadPerRank = 27;
            split.baseValue = 2;
            split.valuePerRank = 2;
            split.splitDamageMultiplier = .3f;
            split.splitSpread = 80;
            follow.baseValue = 11;
            follow.valuePerRank = 5;
            var state = new WeaponState(game.weaponDefinition, copies);
            state.Multishot = 1;
            state.Split = 1;
            state.FollowUpPower = 2;
            var snapshot = state.Snapshot();
            Require(state.ShotCount == 5 && state.Spread == 27 && snapshot.SplitCount == 4,
                "asset values control shot counts and angles");
            Require(snapshot.FollowUpDamage == 21 && snapshot.SplitDamageMultiplier == .3f && snapshot.SplitSpread == 80,
                "asset values control secondary damage and spread");
            Require(multi.GetDescription().Contains("4") && split.GetDescription().Contains("30%"),
                "description tokens reflect configured values");
            follow.baseValue = 999;
            Require(snapshot.FollowUpDamage == 21, "already spawned snapshots stay immutable");
        }
        finally
        {
            foreach (var copy in copies)
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }
        return "PASS: actual prefab references, fifteen upgrade assets, Canvas layout, UI raycasts/clicks, upgrade binding, pause/results, configurable counts/damage/spread and immutable snapshots.";
    }
}
