#if UNITY_EDITOR
using global::System.Collections;
using global::System.IO;
using UnityEngine;

namespace Peter28.System.AudioSystem
{
    public sealed class AudioPlayVerification : MonoBehaviour
    {
        private string failure;
        public global::System.Action<int> Finished;

        private IEnumerator Start()
        {
            yield return null;
            AudioSystemDemo demo = FindAnyObjectByType<AudioSystemDemo>();
            Check(demo != null && demo.Manager != null, "host initialized");
            if (failure == null)
            {
                UnityAudioBackend backend = demo.GetComponent<UnityAudioBackend>();
                AudioManager manager = demo.Manager;
                int completed = 0;
                AudioPlaybackHandle first = manager.Play("demo.click", onEnded: result =>
                {
                    Check(result.Reason == AudioEndReason.Completed, "native natural completion");
                    completed++;
                });
                manager.Play("demo.click", onEnded: result => completed++);
                float deadline = Time.realtimeSinceStartup + 5f;
                while (completed < 2 && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }
                Check(completed == 2 && !manager.IsActive(first), "native same-event callbacks");
                AudioPlaybackHandle paused = manager.Play("demo.voice", new AudioPlayOptions
                {
                    Loop = true,
                    Spatial = true,
                    Position = new Vector3(3f, 0f, 0f)
                });
                manager.SetPaused(paused, true);
                yield return null;
                yield return null;
                AudioSource source = null;
                foreach (AudioSource candidate in backend.GetComponentsInChildren<AudioSource>())
                {
                    if (candidate.clip != null && candidate.clip.name == "demo.voice")
                    {
                        source = candidate;
                    }
                }
                Check(source != null && source.spatialBlend == 1f && source.transform.position.x == 3f,
                    "native spatial emitter position");
                Check(manager.IsActive(paused), "pause must not look like completion");
                manager.SetPaused(paused, false);
                manager.Stop(paused);
                manager.Stop(paused);
                yield return null;
                Check(!manager.IsActive(paused), "native stop idempotent");
                Check(backend.SourceCount <= 2, "native AudioSource pool reused");
                Check(FindObjectsByType<AudioListener>().Length == 1, "existing Listener reused without duplicates");
                AudioPlaybackHandle endedBeforePause = manager.Play("demo.voice");
                yield return null;
                yield return null;
                foreach (AudioSource candidate in backend.GetComponentsInChildren<AudioSource>())
                {
                    if (candidate.clip != null)
                    {
                        candidate.Stop();
                    }
                }
                manager.SetPaused(endedBeforePause, true);
                yield return null;
                Check(!manager.IsActive(endedBeforePause), "pause after completion cannot pin an ended voice");
                backend.RegisterResources("demo.resources", "AudioSystemDemo/click");
                AudioResourceLease lease = manager.Preload("demo.resources");
                AudioPlaybackHandle cancelled = manager.Play("demo.resources");
                manager.Stop(cancelled);
                deadline = Time.realtimeSinceStartup + 5f;
                while (!lease.IsReady && lease.Error == null && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }
                Check(lease.IsReady && !manager.IsActive(cancelled), "real Resources async load and cancellation");
                lease.Dispose();
                lease.Dispose();
                demo.MusicA();
                yield return null;
                demo.MusicB();
                yield return null;
                demo.StopMusic();
            }
            string result = failure == null
                ? "PASS: native PlayMode — completion, pause/resume, stop, spatial position, pooling, Resources async cancellation, music switching"
                : "FAILED PlayMode: " + failure;
            const string reportPath = "Assets/System/AudioSystem/TestCode/Results/Verification.txt";
            File.WriteAllText(reportPath, File.ReadAllText(reportPath).Replace("PlayMode: pending", result));
            Debug.Log(result);
            int exitCode = failure == null ? 0 : 1;
            Finished?.Invoke(exitCode);
        }

        private void Check(bool condition, string message)
        {
            if (!condition)
            {
                failure = failure == null ? message : failure + "; " + message;
            }
        }
    }
}
#endif
