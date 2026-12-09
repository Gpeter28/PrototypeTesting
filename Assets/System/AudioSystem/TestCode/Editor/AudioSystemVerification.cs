using global::System;
using global::System.Collections.Generic;
using global::System.IO;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Peter28.System.AudioSystem
{
    public static class AudioSystemVerification
    {
        private static readonly List<string> results = new List<string>();
        private const string BatchKey = "AudioSystem.BatchVerification";
        public const string ScenePath = "Assets/System/AudioSystem/TestCode/AudioSystemDemo.unity";
        public const string ReportPath = "Assets/System/AudioSystem/TestCode/Results/Verification.txt";

        [CliCommand("audio_verify", "Verify backend-independent playback and resource lifecycle in Edit mode")]
        public static string Verify()
        {
            if (EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("Run lifecycle verification in Edit mode");
            }
            results.Clear();
            Test("same-event instances, shared load, independent callbacks and reentrant Play", (manager, backend) =>
            {
                int callbacks = 0;
                AudioPlaybackHandle first = manager.Play("hit", onEnded: result =>
                {
                    Check(result.Reason == AudioEndReason.Completed, "natural completion reason");
                    callbacks++;
                    manager.Play("hit");
                });
                manager.Play("hit", onEnded: result => callbacks++);
                manager.Tick(0f);
                Check(backend.Loads == 1 && backend.Voices.Count == 2, "load coalesced");
                backend.Voices[0].Finished = true;
                manager.Tick(0f);
                Check(callbacks == 1 && !manager.IsActive(first) && manager.ActiveCount == 2, "first callback isolated");
                backend.Voices[1].Finished = true;
                manager.Tick(0f);
                Check(callbacks == 2 && backend.Releases == 0, "new playback retains resource");
            });
            Test("preload lease pins resources; release is idempotent", (manager, backend) =>
            {
                AudioResourceLease lease = manager.Preload("shared");
                manager.Play("shared");
                manager.Tick(0f);
                Check(lease.IsReady, "preload ready");
                backend.Voices[0].Finished = true;
                manager.Tick(1f);
                Check(backend.Releases == 0, "preload still owns resource");
                lease.Dispose();
                lease.Dispose();
                manager.Tick(0f);
                Check(backend.Releases == 1, "released once");
            });
            Test("cancel during shared async load does not cancel another request", (manager, backend) =>
            {
                backend.AutoComplete = false;
                int callbacks = 0;
                AudioPlaybackHandle first = manager.Play("async", onEnded: result =>
                {
                    Check(result.Reason == AudioEndReason.Cancelled, "cancel reason");
                    callbacks++;
                });
                AudioPlaybackHandle second = manager.Play("async");
                manager.Stop(first);
                manager.Stop(first);
                backend.Pending["async"].SetResult(new object());
                manager.Tick(0f);
                Check(callbacks == 1 && backend.Loads == 1 && backend.Voices.Count == 1, "cancelled request never plays");
                Check(manager.IsActive(second), "other request survives");
            });
            Test("all waiters cancelled: late resource is released without playback", (manager, backend) =>
            {
                backend.AutoComplete = false;
                AudioPlaybackHandle handle = manager.Play("late");
                manager.Stop(handle);
                backend.Pending["late"].SetResult(new object());
                manager.Tick(0f);
                Check(backend.Voices.Count == 0 && backend.Releases == 1, "late completion reclaimed");
            });
            Test("expired one-shot never starts", (manager, backend) =>
            {
                backend.AutoComplete = false;
                AudioEndReason reason = AudioEndReason.Completed;
                manager.Play("stale", new AudioPlayOptions
                {
                    MaxStartDelay = 0.1f
                }, result => reason = result.Reason);
                backend.Pending["stale"].SetResult(new object());
                manager.Tick(0.2f);
                Check(reason == AudioEndReason.Expired && backend.Voices.Count == 0, "deadline enforced");
            });
            Test("pending Seek/Pause and independent channel pause", (manager, backend) =>
            {
                AudioPlaybackHandle handle = manager.Play("pause", new AudioPlayOptions
                {
                    Channel = AudioChannel.Voice
                });
                manager.SetPaused(handle, true);
                manager.Seek(handle, 0.4f);
                manager.Tick(0f);
                TestAudioVoice voice = backend.Voices[0];
                Check(voice.Paused && Mathf.Approximately(voice.SeekPosition, 0.4f), "pending commands applied");
                manager.SetChannelPaused(AudioChannel.Voice, true);
                manager.SetPaused(handle, false);
                Check(voice.Paused, "channel pause remains");
                manager.SetChannelPaused(AudioChannel.Voice, false);
                Check(!voice.Paused, "resumed");
            });
            Test("stop acknowledgement holds resource; finalize exactly once", (manager, backend) =>
            {
                backend.DeferStop = true;
                int callbacks = 0;
                AudioPlaybackHandle handle = manager.Play("stop", onEnded: result =>
                {
                    Check(result.Reason == AudioEndReason.Stopped, "stop reason");
                    callbacks++;
                });
                manager.Tick(0f);
                manager.Stop(handle);
                manager.Stop(handle);
                manager.Tick(1f);
                Check(manager.IsActive(handle) && backend.Releases == 0 && callbacks == 0, "held until acknowledgement");
                backend.Voices[0].Finished = true;
                manager.Tick(0f);
                manager.Stop(handle);
                manager.Tick(0f);
                Check(callbacks == 1 && backend.Releases == 1 && backend.Voices[0].DisposeCount == 1, "exactly once");
            });
            Test("destroyed owner with asynchronous Stop still finishes", (manager, backend) =>
            {
                backend.DeferStop = true;
                GameObject owner = new GameObject("Test owner");
                AudioEndReason reason = AudioEndReason.Completed;
                manager.Play("owner", new AudioPlayOptions
                {
                    Owner = owner
                }, result => reason = result.Reason);
                manager.Tick(0f);
                UnityEngine.Object.DestroyImmediate(owner);
                manager.Tick(0f);
                Check(backend.Voices[0].StopRequested, "owner stop issued");
                backend.Voices[0].Finished = true;
                manager.Tick(0f);
                Check(reason == AudioEndReason.OwnerDestroyed && manager.ActiveCount == 0, "owner cleanup complete");
            });
            Test("master/channel/instance volume composition and options copied", (manager, backend) =>
            {
                AudioPlayOptions options = new AudioPlayOptions
                {
                    Volume = 0.8f,
                    Channel = AudioChannel.Music
                };
                AudioPlaybackHandle handle = manager.Play("volume", options);
                options.Volume = 0f;
                manager.SetMasterVolume(0.5f);
                manager.SetChannelVolume(AudioChannel.Music, 0.25f);
                manager.Tick(0f);
                Check(Mathf.Approximately(backend.Voices[0].Volume, 0.1f), "gain composed");
                manager.SetVolume(handle, 0.4f);
                Check(Mathf.Approximately(backend.Voices[0].Volume, 0.05f), "instance gain updated");
            });
            Test("failed load completes explicitly and can be retried", (manager, backend) =>
            {
                backend.AutoComplete = false;
                AudioEndReason reason = AudioEndReason.Completed;
                manager.Play("missing", onEnded: result => reason = result.Reason);
                backend.Pending["missing"].SetException(new InvalidOperationException("Missing asset"));
                manager.Tick(0f);
                Check(reason == AudioEndReason.Failed && manager.CachedResourceCount == 0, "failure cleaned");
                manager.Play("missing");
                Check(backend.Loads == 2, "retry starts new load");
            });
            Test("voice creation failure rolls back the resource lease", (manager, backend) =>
            {
                backend.FailVoiceCreation = true;
                AudioEndReason reason = AudioEndReason.Completed;
                manager.Play("allocation", onEnded: result => reason = result.Reason);
                manager.Tick(0f);
                Check(reason == AudioEndReason.Failed && backend.Releases == 1 && manager.ActiveCount == 0,
                    "allocation failure cleaned");
            });
            Test("request budget reports failure without evicting existing voice", (manager, backend) =>
            {
                manager.MaxActiveRequests = 1;
                manager.Play("first");
                AudioEndReason reason = AudioEndReason.Completed;
                manager.Play("second", onEnded: result => reason = result.Reason);
                manager.Tick(0f);
                Check(reason == AudioEndReason.Failed && backend.Loads == 1, "budget enforced");
            });
            Test("latest music request wins even if old load completes later", (manager, backend) =>
            {
                backend.AutoComplete = false;
                using (AudioMusicDirector music = new AudioMusicDirector(manager))
                {
                    music.TransitionTo("a");
                    music.TransitionTo("b");
                    backend.Pending["b"].SetResult(new object());
                    manager.Tick(0f);
                    music.Tick(1f);
                    backend.Pending["a"].SetResult(new object());
                    manager.Tick(0f);
                    music.Tick(0f);
                    Check(backend.Voices.Count == 1 && manager.ActiveCount == 1, "stale music never plays");
                }
            });
            Test("failed music replacement preserves current music", (manager, backend) =>
            {
                using (AudioMusicDirector music = new AudioMusicDirector(manager))
                {
                    music.TransitionTo("good");
                    manager.Tick(0f);
                    music.Tick(1f);
                    AudioPlaybackHandle previous = music.Current;
                    backend.AutoComplete = false;
                    music.TransitionTo("bad");
                    backend.Pending["bad"].SetException(new InvalidOperationException("No music"));
                    manager.Tick(0f);
                    music.Tick(1f);
                    Check(manager.IsActive(previous) && music.LastError != null, "old music survives failure");
                }
            });
            Test("speech priority, non-interruptible slot and speaker cooldown", (manager, backend) =>
            {
                using (AudioVoiceDirector speech = new AudioVoiceDirector(manager))
                {
                    Check(speech.TryPlay("line", "NPC", 1, true, 2f, out AudioPlaybackHandle first), "first accepted");
                    manager.Tick(0f);
                    Check(!speech.TryPlay("line", "NPC", 10, true, 0f, out _), "speaker cooldown");
                    Check(!speech.TryPlay("line", "Other", 0, true, 0f, out _), "low priority rejected");
                    Check(speech.TryPlay("line", "Other", 10, false, 0f, out _), "higher priority interrupts");
                    Check(!manager.IsActive(first), "previous instance stopped");
                    Check(!speech.TryPlay("line", "Third", 100, true, 0f, out _), "protected speech stays");
                }
            });
            Test("shutdown handles completed-but-unpolled loads and pending requests", (manager, backend) =>
            {
                int callbacks = 0;
                manager.Play("ready", onEnded: result => callbacks++);
                backend.AutoComplete = false;
                manager.Play("pending", onEnded: result => callbacks++);
                manager.Dispose();
                manager.Dispose();
                Check(callbacks == 2 && backend.Releases == 1 && backend.Shutdowns == 1, "shutdown balanced");
            });
            Test("a completion callback can dispose the manager safely", (manager, backend) =>
            {
                manager.Play("callback", onEnded: result => manager.Dispose());
                manager.Tick(0f);
                backend.Voices[0].Finished = true;
                manager.Tick(0f);
                Check(backend.Shutdowns == 1, "reentrant shutdown");
            });
            string report = "PASS: " + results.Count + " lifecycle scenarios\n" + string.Join("\n", results);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, report + "\nPlayMode: pending\n");
            Debug.Log(report);
            return report;
        }

        [MenuItem("Tools/Audio System/Create Demo Scene")]
        public static void CreateDemoScene()
        {
            if (EditorApplication.isPlaying)
            {
                return;
            }
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            string wav = "Assets/System/AudioSystem/TestCode/Resources/AudioSystemDemo/click.wav";
            if (File.Exists(ScenePath) && File.Exists(wav))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(wav));
            using (BinaryWriter writer = new BinaryWriter(File.Create(wav)))
            {
                const int count = 22050;
                writer.Write(global::System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + count * 2);
                writer.Write(global::System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(22050);
                writer.Write(44100);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(global::System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(count * 2);
                for (int i = 0; i < count; i++)
                {
                    writer.Write((short)(Mathf.Sin(i * 2f * Mathf.PI * 440f / 22050f) * 2000f));
                }
            }
            AssetDatabase.ImportAsset(wav, ImportAssetOptions.ForceSynchronousImport);
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject cameraObject = new GameObject("Main Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.06f, 0.09f);
            cameraObject.AddComponent<AudioListener>();
            GameObject root = new GameObject("Audio System Demo");
            root.AddComponent<UnityAudioBackend>();
            root.AddComponent<AudioSystemHost>();
            root.AddComponent<AudioSystemDemo>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        public static void RunBatch()
        {
            try
            {
                Verify();
                CreateDemoScene();
                SessionState.SetBool(BatchKey, true);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
                File.WriteAllText(ReportPath, "FAILED: " + exception);
                EditorApplication.Exit(1);
            }
        }

        [InitializeOnLoadMethod]
        private static void RegisterPlayVerification()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(BatchKey, false))
                {
                    SessionState.SetBool(BatchKey, false);
                    AudioPlayVerification runner = new GameObject("Audio PlayMode Verification").AddComponent<AudioPlayVerification>();
                    runner.Finished = exitCode => EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
                }
            };
        }

        private static void Test(string name, Action<AudioManager, TestAudioBackend> action)
        {
            GameObject root = new GameObject("Audio verification");
            TestAudioBackend backend = root.AddComponent<TestAudioBackend>();
            AudioManager manager = new AudioManager(backend)
            {
                ResourceIdleSeconds = 0f
            };
            try
            {
                action(manager, backend);
                results.Add("PASS: " + name);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(name + ": " + exception.Message, exception);
            }
            finally
            {
                manager.Dispose();
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
