using global::System;
using Peter28.System.SkillSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Peter28.System.CinematicSystem
{
    public static class CinematicSkillAlignmentChecks
    {
        [MenuItem("Peter28/Cinematic/Verify Skill Hit Alignment")]
        private static void Verify()
        {
            Debug.Log(Run());
        }

        [MenuItem("Peter28/Cinematic/Verify Skill Hit Alignment", true)]
        private static bool CanVerify()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        public static string Run()
        {
            if (!CanVerify())
            {
                throw new InvalidOperationException("请在编辑模式运行演出对齐检查。");
            }
            Scene scene = EditorSceneManager.NewPreviewScene();
            SkillDefinition skill = ScriptableObject.CreateInstance<SkillDefinition>();
            CinematicSequence sequence = ScriptableObject.CreateInstance<CinematicSequence>();
            try
            {
                GameObject actor = EditorUtility.CreateGameObjectWithHideFlags("Skill alignment preview", HideFlags.HideAndDontSave);
                SceneManager.MoveGameObjectToScene(actor, scene);
                Vector3 initial = new Vector3(7f, 1f, 3f);
                actor.transform.position = initial;
                var director = actor.AddComponent<CinematicDirector>();
                director.Sequence = sequence;
                sequence.Duration = 2f;
                director.Bindings.Add(new CinematicBinding
                {
                    Id = "actor",
                    Target = actor.transform
                });
                var track = new PoseTrack
                {
                    BindingId = "actor"
                };
                track.Keys.Add(new PoseKeyframe());
                track.Keys.Add(new PoseKeyframe
                {
                    Time = 2f,
                    Position = Vector3.right * 6f
                });
                sequence.Tracks.Add(track);
                skill.FramesPerSecond = 30;
                skill.TotalFrames = 30;
                var hit = new SkillHitFrame
                {
                    Frame = 7
                };
                skill.Hits.Add(hit);

                if (!CinematicEditorWindow.TryGetHitTime(skill, hit, 0.1f, sequence.Duration, out float seconds) ||
                    !Mathf.Approximately(seconds, 1f / 3f))
                {
                    throw new InvalidOperationException("Skill start offset and authored frame rate must both affect preview time.");
                }
                if (CinematicEditorWindow.TryGetHitTime(skill, hit, 2f, sequence.Duration, out _))
                {
                    throw new InvalidOperationException("An out-of-range hit must not silently preview the end pose.");
                }
                var panel = new CinematicEditorPanel(director, null);
                panel.Seek(seconds);
                if (!director.IsPreviewing || !Mathf.Approximately(director.TimeSeconds, seconds) ||
                    Vector3.Distance(actor.transform.position, Vector3.right) > 0.0001f)
                {
                    throw new InvalidOperationException("The board must sample the actual pose at the unsnapped hit time.");
                }
                director.EndPreview();
                if (actor.transform.position != initial || director.IsPreviewing)
                {
                    throw new InvalidOperationException("Leaving preview must restore the original scene pose.");
                }
                return "PASS: skill frame + start offset, precision, range checks, cinematic pose sampling and restoration.";
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                UnityEngine.Object.DestroyImmediate(sequence);
                UnityEngine.Object.DestroyImmediate(skill);
            }
        }
    }
}
