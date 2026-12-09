using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.SkillSystem
{
    public sealed class SkillPlayback
    {
        // Keep authored order when several independent strikes land on the same frame.
        private readonly List<(int Frame, int Order, SkillHitFrame Hit)> schedule = new List<(int, int, SkillHitFrame)>();
        private const double FrameTolerance = 0.000001d;
        private Action<SkillHitFrame> onHit;
        private double elapsedFrames;
        private int frameCount;
        private int frameRate;
        private int nextHit;
        private int generation;
        private bool dispatching;

        public bool IsPlaying { get; private set; }
        public int CurrentFrame { get; private set; } = -1;

        public void Start(SkillDefinition skill, Action<SkillHitFrame> onHit)
        {
            if (skill == null)
            {
                throw new ArgumentNullException(nameof(skill));
            }
            Cancel();
            frameRate = Mathf.Max(1, skill.FramesPerSecond);
            frameCount = Mathf.Max(1, skill.TotalFrames);
            this.onHit = onHit;
            if (skill.Hits != null)
            {
                for (int i = 0; i < skill.Hits.Count; i++)
                {
                    SkillHitFrame hit = skill.Hits[i];
                    if (hit != null && hit.Frame >= 0 && hit.Frame < frameCount)
                    {
                        schedule.Add((hit.Frame, i, hit));
                    }
                }
                schedule.Sort(CompareHits);
            }
            IsPlaying = true;
            DispatchDueHits();
        }

        public void Tick(float deltaSeconds)
        {
            if (!IsPlaying || !float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
            {
                return;
            }
            elapsedFrames = Math.Min(frameCount, elapsedFrames + (double)deltaSeconds * frameRate);
            DispatchDueHits();
        }

        public void Cancel()
        {
            generation++;
            IsPlaying = false;
            CurrentFrame = -1;
            elapsedFrames = 0;
            nextHit = 0;
            onHit = null;
            schedule.Clear();
            dispatching = false;
        }

        private static int CompareHits((int Frame, int Order, SkillHitFrame Hit) left, (int Frame, int Order, SkillHitFrame Hit) right)
        {
            int byFrame = left.Frame.CompareTo(right.Frame);
            return byFrame == 0 ? left.Order.CompareTo(right.Order) : byFrame;
        }

        private void DispatchDueHits()
        {
            if (dispatching)
            {
                return;
            }
            int currentGeneration = generation;
            dispatching = true;
            try
            {
                while (currentGeneration == generation)
                {
                    int reached = (int)Math.Min(frameCount - 1d, elapsedFrames + FrameTolerance);
                    if (nextHit < schedule.Count && schedule[nextHit].Frame <= reached)
                    {
                        var item = schedule[nextHit++];
                        CurrentFrame = item.Frame;
                        onHit?.Invoke(item.Hit);
                        continue;
                    }
                    CurrentFrame = reached;
                    if (elapsedFrames + FrameTolerance >= frameCount)
                    {
                        IsPlaying = false;
                        onHit = null;
                        schedule.Clear();
                    }
                    break;
                }
            }
            finally
            {
                // A callback can already have started and dispatched a different skill.
                if (currentGeneration == generation)
                {
                    dispatching = false;
                }
            }
        }
    }
}
