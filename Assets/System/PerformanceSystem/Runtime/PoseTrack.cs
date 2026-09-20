using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.PerformanceSystem
{
    [global::System.Serializable]
    public sealed class PoseTrack
    {
        public string BindingId;
        public bool SmoothInterpolation;
        public List<PoseKeyframe> Keys = new List<PoseKeyframe>();

        public bool Evaluate(float time, out Pose pose)
        {
            pose = default;
            if (Keys.Count == 0)
            {
                return false;
            }
            PoseKeyframe before = null;
            PoseKeyframe after = null;
            foreach (PoseKeyframe key in Keys)
            {
                if (key.Time <= time && (before == null || key.Time > before.Time))
                {
                    before = key;
                }
                if (key.Time >= time && (after == null || key.Time < after.Time))
                {
                    after = key;
                }
            }
            before ??= after;
            after ??= before;
            float t = Mathf.Approximately(before.Time, after.Time) ? 0f : Mathf.InverseLerp(before.Time, after.Time, time);
            if (SmoothInterpolation)
            {
                t = Mathf.SmoothStep(0f, 1f, t);
            }
            pose = new Pose(Vector3.Lerp(before.Position, after.Position, t), Quaternion.Slerp(Quaternion.Euler(before.EulerAngles), Quaternion.Euler(after.EulerAngles), t));
            return true;
        }

        public PoseKeyframe Record(float time, Transform target)
        {
            PoseKeyframe key = FindKey(time);
            if (key == null)
            {
                key = new PoseKeyframe();
                Keys.Add(key);
            }
            key.Time = time;
            key.Position = target.position;
            key.EulerAngles = target.eulerAngles;
            Sort();
            return key;
        }

        public PoseKeyframe FindKey(float time)
        {
            return Keys.Find(key => Mathf.Abs(key.Time - time) < 0.001f);
        }

        public void MoveKey(PoseKeyframe key, float time)
        {
            if (key == null || !Keys.Contains(key))
            {
                return;
            }
            PoseKeyframe existing = FindKey(time);
            if (existing != null && existing != key)
            {
                Keys.Remove(existing);
            }
            key.Time = time;
            Sort();
        }

        public void Sort()
        {
            Keys.Sort((left, right) => left.Time.CompareTo(right.Time));
        }
    }
}
