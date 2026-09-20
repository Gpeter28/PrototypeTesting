using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.PerformanceSystem
{
    public static class VerifyPerformanceFlow
    {
        public static string Run()
        {
            PerformanceSequence sequence = ScriptableObject.CreateInstance<PerformanceSequence>();
            sequence.Duration = 10f;
            PoseTrack camera = new PoseTrack
            {
                BindingId = "camera"
            };
            camera.Keys.Add(Key(4f, Vector3.right * 4f, Vector3.up * 90f));
            camera.Keys.Add(Key(0f, Vector3.zero, Vector3.zero));
            camera.Keys.Add(Key(8f, Vector3.right * 4f, Vector3.up * 180f));
            PoseTrack actor = new PoseTrack
            {
                BindingId = "actor"
            };
            actor.Keys.Add(Key(2f, Vector3.one, Vector3.zero));
            actor.Keys.Add(Key(6f, Vector3.one, Vector3.up * 360f));
            sequence.Tracks.Add(camera);
            sequence.Tracks.Add(actor);
            sequence.Tracks.Add(new PoseTrack
            {
                BindingId = "empty"
            });
            try
            {
                List<PerformanceSegment> segments = PerformanceSegment.Build(sequence);
                Require(segments.Count == 6, "Includes leading/trailing holds, skips empty tracks");
                Require(camera.Keys[0].Time == 4f, "Projection never reorders authored keys");
                PerformanceSegment first = segments.Find(segment => segment.Track == camera && segment.Start == 0f);
                Require(first.End == 4f && first.ActionName == "移动 + 转向", "Camera remains one 0-4 segment despite actor key at 2");
                Require(segments.Find(segment => segment.Track == camera && segment.Start == 4f).ActionName == "转向", "Rotation-only segment");
                Require(segments.Find(segment => segment.Track == actor && segment.Start == 2f).ActionName == "保持姿态", "Equivalent 0/360 degree rotations hold");
                Require(segments.Find(segment => segment.Track == actor && segment.Start == 0f).IsHold, "First key pose held before first key");
                int beforeCount = 0;
                first.Apply(sequence, 0f, 5f, Vector3.zero, Vector3.zero, Vector3.right * 10f, Vector3.up * 45f, () =>
                {
                    Require(first.To.Time == 4f, "Undo callback runs before mutation");
                    beforeCount++;
                });
                Require(beforeCount == 1 && camera.Keys.Count == 3, "Segment edit preserves key count");
                segments = PerformanceSegment.Build(sequence);
                PerformanceSegment next = segments.Find(segment => segment.Track == camera && segment.Start == 5f);
                Require(next.From == first.To && next.From.Position.x == 10f, "Adjacent segment shares edited endpoint");
                camera.Evaluate(2.5f, out Pose sample);
                Require(Mathf.Abs(sample.position.x - 5f) < 0.001f, "Playback uses edited segment");
                string snapshot = JsonUtility.ToJson(sequence);
                Reject(() => first.Apply(sequence, 0f, 8f, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, null));
                Reject(() => first.Apply(sequence, float.NaN, 5f, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, null));
                Reject(() => first.Apply(sequence, 5f, 4f, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, null));
                Reject(() => first.Apply(sequence, 0f, 5f, new Vector3(float.PositiveInfinity, 0f, 0f), Vector3.zero, Vector3.zero, Vector3.zero, null));
                Require(JsonUtility.ToJson(sequence) == snapshot, "Invalid edits are atomic and never remove neighboring keys");
                camera.Keys.Remove(first.To);
                Reject(() => first.Apply(sequence, 0f, 5f, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, null));
                return "PASS: chronological projection, concurrent unsplit segments, movement/rotation/hold labels, empty tracks, endpoint sharing, edited playback, pre-mutation undo callback, invalid/stale edit rejection.";
            }
            finally
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(sequence);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(sequence);
                }
            }
        }

        private static PoseKeyframe Key(float time, Vector3 position, Vector3 rotation)
        {
            return new PoseKeyframe
            {
                Time = time,
                Position = position,
                EulerAngles = rotation
            };
        }

        private static void Reject(Action action)
        {
            try
            {
                action();
            }
            catch (InvalidOperationException)
            {
                return;
            }
            throw new InvalidOperationException("Expected invalid segment edit to be rejected.");
        }

        private static void Require(bool valid, string message)
        {
            if (!valid)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
