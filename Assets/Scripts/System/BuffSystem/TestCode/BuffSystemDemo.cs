using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public sealed class BuffSystemDemo : MonoBehaviour
    {
        [SerializeField] private BuffDemoSettings settings;
        [SerializeField] private BuffComponent target;
        [SerializeField] private BuffDemoActor nearbyEnemy;
        private Vector2 scroll;

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(20f, 20f, 520f, Screen.height - 40f), GUI.skin.box);
            GUILayout.Label("BUFF SYSTEM / DOT + ATTRIBUTE + AREA");
            GUILayout.Label("A = source 101, B = source 202. Same source stacks; different sources coexist.");
            BuffDemoActor actor = target.GetComponent<BuffDemoActor>();
            GUILayout.Label($"Target HP: {actor.Health:F0}   Attack: {actor.Attack:F0}   DOT hits: {actor.Hits}");
            GUILayout.Label($"Nearby enemy HP: {nearbyEnemy.Health:F0}   Area hits: {nearbyEnemy.Hits}");
            if (GUILayout.Button("A: Apply poison"))
            {
                target.Apply(settings.Poison, new BuffSource(101));
            }

            if (GUILayout.Button("B: Apply poison"))
            {
                target.Apply(settings.Poison, new BuffSource(202));
            }

            if (GUILayout.Button("A: Increase attack"))
            {
                target.Apply(settings.Empower, new BuffSource(101));
            }

            if (GUILayout.Button("A: Flame (attack + periodic area damage)"))
            {
                target.Apply(settings.Flame, new BuffSource(101));
            }

            if (GUILayout.Button("Dispel source A"))
            {
                target.RemoveBySource(101);
            }

            if (GUILayout.Button("Reset"))
            {
                actor.ResetActor();
                nearbyEnemy.ResetActor();
            }

            scroll = GUILayout.BeginScrollView(scroll);
            foreach (BuffInstance buff in target.GetInstances())
            {
                GUILayout.Label($"{buff.BuffId} / source {buff.Source.Id} / x{buff.StackCount} / {buff.RemainingTime:F1}s");
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}

