using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.PerformanceSystem
{
    public sealed class PerformanceSegment
    {
        public int TrackIndex { get; private set; }
        public PoseTrack Track { get; private set; }
        public PoseKeyframe From { get; private set; }
        public PoseKeyframe To { get; private set; }
        public float Start { get; private set; }
        public float End { get; private set; }
        public bool IsHold { get; private set; }

        public string ActionName
        {
            get
            {
                bool moved = Vector3.Distance(From.Position, To.Position) > 0.0001f;
                bool rotated = Quaternion.Angle(Quaternion.Euler(From.EulerAngles), Quaternion.Euler(To.EulerAngles)) > 0.01f;
                if (moved && rotated)
                {
                    return "移动 + 转向";
                }
                if (moved)
                {
                    return "移动";
                }
                if (rotated)
                {
                    return "转向";
                }
                return "保持姿态";
            }
        }

        public static List<PerformanceSegment> Build(PerformanceSequence sequence)
        {
            List<PerformanceSegment> result = new List<PerformanceSegment>();
            for (int index = 0; index < sequence.Tracks.Count; index++)
            {
                PoseTrack track = sequence.Tracks[index];
                List<PoseKeyframe> keys = new List<PoseKeyframe>(track.Keys);
                keys.Sort((left, right) => left.Time.CompareTo(right.Time));
                if (keys.Count == 0)
                {
                    continue;
                }
                if (keys[0].Time > 0f)
                {
                    result.Add(Create(index, track, keys[0], keys[0], 0f, keys[0].Time, true));
                }
                for (int i = 0; i < keys.Count - 1; i++)
                {
                    result.Add(Create(index, track, keys[i], keys[i + 1], keys[i].Time, keys[i + 1].Time, false));
                }
                PoseKeyframe last = keys[keys.Count - 1];
                if (last.Time < sequence.Duration)
                {
                    result.Add(Create(index, track, last, last, last.Time, sequence.Duration, true));
                }
            }
            return result;
        }

        public void Apply(PerformanceSequence sequence, float start, float end, Vector3 fromPosition, Vector3 fromAngles, Vector3 toPosition, Vector3 toAngles, Action beforeChange)
        {
            if (IsHold || !sequence.Tracks.Contains(Track) || !Track.Keys.Contains(From) || !Track.Keys.Contains(To))
            {
                throw new InvalidOperationException("此段已变化，请重新选择演出段。");
            }
            if (!PerformanceSequence.IsFinite(start) || !PerformanceSequence.IsFinite(end) || start < 0f || end > sequence.Duration || end - start < 0.001f)
            {
                throw new InvalidOperationException("起止秒数必须位于总时长内，且终点晚于起点至少 0.001 秒。");
            }
            if (!PerformanceSequence.IsFinite(fromPosition) || !PerformanceSequence.IsFinite(fromAngles) || !PerformanceSequence.IsFinite(toPosition) || !PerformanceSequence.IsFinite(toAngles))
            {
                throw new InvalidOperationException("坐标和角度必须为有限数值。");
            }
            foreach (PoseKeyframe key in Track.Keys)
            {
                if (key == From || key == To)
                {
                    continue;
                }
                if ((key.Time > From.Time && key.Time < To.Time) || (key.Time < From.Time && start - key.Time < 0.001f) || (key.Time > To.Time && key.Time - end < 0.001f))
                {
                    throw new InvalidOperationException("时间不能越过或重合相邻关键帧，请先调整相邻段。");
                }
            }
            beforeChange?.Invoke();
            From.Time = start;
            From.Position = fromPosition;
            From.EulerAngles = fromAngles;
            To.Time = end;
            To.Position = toPosition;
            To.EulerAngles = toAngles;
            Start = start;
            End = end;
            Track.Sort();
        }

        private static PerformanceSegment Create(int index, PoseTrack track, PoseKeyframe from, PoseKeyframe to, float start, float end, bool hold)
        {
            return new PerformanceSegment
            {
                TrackIndex = index,
                Track = track,
                From = from,
                To = to,
                Start = start,
                End = end,
                IsHold = hold
            };
        }
    }
}
