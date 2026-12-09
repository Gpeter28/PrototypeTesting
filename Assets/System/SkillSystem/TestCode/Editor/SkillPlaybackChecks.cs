using global::System;
using global::System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.SkillSystem
{
    public static class SkillPlaybackChecks
    {
        [MenuItem("Tools/Peter28/Skills/Verify Hit Frame Timing")]
        private static void Verify()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            SkillDefinition skill = ScriptableObject.CreateInstance<SkillDefinition>();
            try
            {
                skill.FramesPerSecond = 10;
                skill.TotalFrames = 5;
                var last = Hit(4);
                var first = Hit(0);
                var mid = Hit(2);
                var secondAtMid = Hit(2);
                skill.Hits.Add(last);
                skill.Hits.Add(first);
                skill.Hits.Add(mid);
                skill.Hits.Add(secondAtMid);
                var delivered = new List<SkillHitFrame>();
                var playback = new SkillPlayback();
                playback.Start(skill, hit =>
                {
                    Require(playback.IsPlaying && playback.CurrentFrame == hit.Frame, "frame visible during hit");
                    delivered.Add(hit);
                });
                Require(delivered.Count == 1 && delivered[0] == first, "frame zero is immediate");
                playback.Tick(-1f);
                playback.Tick(float.NaN);
                playback.Tick(float.PositiveInfinity);
                playback.Tick(0.15f);
                Require(delivered.Count == 1 && playback.CurrentFrame == 1, "no early hit");
                playback.Tick(0.25f);
                Require(delivered.Count == 4 && delivered[1] == mid && delivered[2] == secondAtMid && delivered[3] == last, "crossed frames and authored order");
                Require(playback.IsPlaying && playback.CurrentFrame == 4, "last frame has its full duration");
                playback.Tick(1f);
                playback.Tick(1f);
                Require(!playback.IsPlaying && playback.CurrentFrame == 4 && delivered.Count == 4, "no repeat after completion");

                delivered.Clear();
                playback.Start(skill, hit =>
                {
                    delivered.Add(hit);
                    if (hit == mid)
                    {
                        playback.Cancel();
                    }
                });
                playback.Tick(1f);
                Require(!playback.IsPlaying && playback.CurrentFrame == -1 && delivered.Count == 2, "interrupted hits stop immediately");

                delivered.Clear();
                playback.Start(skill, hit =>
                {
                    if (hit == mid)
                    {
                        playback.Start(skill, delivered.Add);
                    }
                });
                playback.Tick(1f);
                Require(playback.IsPlaying && playback.CurrentFrame == 0 && delivered.Count == 1 && delivered[0] == first, "replacement keeps its own clock");
                playback.Tick(1f);
                Require(!playback.IsPlaying && delivered.Count == 4, "replacement completes independently");

                delivered.Clear();
                playback.Start(skill, hit =>
                {
                    delivered.Add(hit);
                    if (hit == first)
                    {
                        playback.Tick(1f);
                    }
                });
                Require(!playback.IsPlaying && delivered.Count == 4, "nested tick dispatches each hit once");
                return "PASS: frame zero, stable multi-hit order, frame skips, cancellation, replacement and reentrant ticks.";
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(skill);
            }
        }

        private static SkillHitFrame Hit(int frame)
        {
            return new SkillHitFrame
            {
                Frame = frame
            };
        }

        private static void Require(bool condition, string rule)
        {
            if (!condition)
            {
                throw new InvalidOperationException("Skill playback failed: " + rule);
            }
        }
    }
}
