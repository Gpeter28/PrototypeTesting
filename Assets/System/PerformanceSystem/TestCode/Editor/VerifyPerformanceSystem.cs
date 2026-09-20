using global::System;
using global::System.IO;
using Peter28.System.DialogueSystem;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.PerformanceSystem
{
    public static class VerifyPerformanceSystem
    {
        public static string Run()
        {
            GameObject root = new GameObject("Performance verification");
            PerformanceSequence source = ScriptableObject.CreateInstance<PerformanceSequence>();
            source.Duration = 4f;
            PerformanceDirector director = root.AddComponent<PerformanceDirector>();
            GameObject parent = new GameObject("Parent");
            parent.transform.SetParent(root.transform);
            parent.transform.position = new Vector3(20f, 0f, 0f);
            GameObject child = new GameObject("Child");
            child.transform.SetParent(parent.transform);
            child.transform.position = new Vector3(21f, 1f, 0f);
            Light controller = root.AddComponent<Light>();
            controller.enabled = false;
            director.SuspendDuringPreview = new Behaviour[]
            {
                controller
            };
            source.Tracks.Add(CreateTrack("child", new Vector3(2f, 1f, 0f), new Vector3(6f, 1f, 0f)));
            source.Tracks.Add(CreateTrack("parent", Vector3.zero, new Vector3(4f, 0f, 0f)));
            director.Sequence = source;
            director.Bindings.Add(new PerformanceBinding
            {
                Id = "parent",
                Target = parent.transform
            });
            director.Bindings.Add(new PerformanceBinding
            {
                Id = "child",
                Target = child.transform
            });
            try
            {
                Require(director.ValidateBindings(out _), "Valid graph and binding");
                director.Seek(2f);
                Require(Near(parent.transform.position, new Vector3(2f, 0f, 0f)), "Interpolated parent position");
                Require(Near(child.transform.position, new Vector3(4f, 1f, 0f)), "Child world pose independent of track order");
                director.Seek(4f);
                director.Seek(1f);
                Require(Near(parent.transform.position, Vector3.right), "Backward seeking recomputes without accumulated state");
                Require(Quaternion.Angle(parent.transform.rotation, Quaternion.Euler(0f, 22.5f, 0f)) < 0.01f, "Rotation interpolation");
                director.SetTargetPose("parent", new Vector3(9f, 0f, 0f), new Vector3(0f, 60f, 0f));
                PoseKeyframe recorded = director.RecordKey("parent");
                PoseTrack track = director.EditableSequence.Tracks[1];
                Require(track.Keys.Count == 3 && Mathf.Approximately(recorded.Time, 1f), "Record current second");
                director.RecordKey("parent");
                Require(track.Keys.Count == 3, "Same timestamp replaces key");
                track.MoveKey(recorded, 2f);
                director.Seek(2f);
                Require(Near(parent.transform.position, new Vector3(9f, 0f, 0f)), "Retimed key samples correctly");
                track.Keys.Remove(recorded);
                director.Seek(2f);
                Require(Near(parent.transform.position, new Vector3(2f, 0f, 0f)), "Delete returns interpolation to original curve");
                director.Play();
                director.Tick(0.5f);
                director.Pause();
                Require(Mathf.Approximately(director.TimeSeconds, 2.5f), "Playback uses seconds");
                director.Tick(1f);
                Require(Mathf.Approximately(director.TimeSeconds, 2.5f), "Pause stops ticking");
                director.EndPreview();
                Require(Near(parent.transform.position, new Vector3(20f, 0f, 0f)) && Near(child.transform.position, new Vector3(21f, 1f, 0f)), "Preview restores hierarchy");
                Require(!controller.enabled, "Preserves prior enabled state");
                string jsonPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/performance-test.json"));
                PerformanceStorage.Save(director.EditableSequence, jsonPath);
                director.EditableSequence.Duration = 99f;
                PerformanceStorage.Load(director.EditableSequence, jsonPath);
                Require(director.EditableSequence.Duration == 4f, "JSON save/load round trip");
                File.WriteAllText(jsonPath, "{\"Duration\":-2,\"Tracks\":[]}");
                bool invalidRejected = false;
                try
                {
                    PerformanceStorage.Load(director.EditableSequence, jsonPath);
                }
                catch (InvalidOperationException)
                {
                    invalidRejected = true;
                }
                Require(invalidRejected && director.EditableSequence.Duration == 4f, "Bad JSON cannot replace live data");
                if (Application.isPlaying)
                {
                    Require(director.EditableSequence != source, "Runtime authoring uses a working copy");
                    director.EditableSequence.Duration = 5f;
                    Require(source.Duration == 4f, "Runtime edits do not mutate source asset");
                    director.EditableSequence.Duration = 4f;
                }
                DialogueContext context = new DialogueContext();
                context.BindPerformance("test", director);
                PlayTimelineAction action = ScriptableObject.CreateInstance<PlayTimelineAction>();
                action.PerformanceId = "test";
                IDialoguePerformance performance = action.CreatePerformance(context);
                director.Tick(4f);
                Require(performance.Tick(0f), "Dialogue timeline bridge completes");
                performance.Dispose();
                Require(!director.IsPreviewing && Near(parent.transform.position, new Vector3(20f, 0f, 0f)), "Dialogue disposal restores preview");
                Destroy(action);
                director.Seek(2f);
                director.enabled = false;
                Require(!director.IsPreviewing && Near(parent.transform.position, new Vector3(20f, 0f, 0f)), "Component disable restores scene");
                return "PASS: deterministic seek, parent/child order, translation/rotation interpolation, record/replace/retime/delete, play/pause, restoration, JSON validation, runtime isolation and dialogue integration. Mode=" + (Application.isPlaying ? "Runtime" : "Editor");
            }
            finally
            {
                director.EndPreview();
                Destroy(root);
                Destroy(source);
            }
        }

        private static PoseTrack CreateTrack(string id, Vector3 from, Vector3 to)
        {
            PoseTrack track = new PoseTrack
            {
                BindingId = id
            };
            track.Keys.Add(new PoseKeyframe
            {
                Time = 0f,
                Position = from
            });
            track.Keys.Add(new PoseKeyframe
            {
                Time = 4f,
                Position = to,
                EulerAngles = new Vector3(0f, 90f, 0f)
            });
            return track;
        }

        private static bool Near(Vector3 left, Vector3 right)
        {
            return Vector3.Distance(left, right) < 0.001f;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Destroy(UnityEngine.Object value)
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(value);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(value);
            }
        }
    }
}
