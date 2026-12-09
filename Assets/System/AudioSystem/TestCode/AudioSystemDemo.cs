using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.AudioSystem
{
    /// <summary>Generated tones keep the demo independent of downloaded audio or middleware.</summary>
    [RequireComponent(typeof(UnityAudioBackend), typeof(AudioSystemHost))]
    public sealed class AudioSystemDemo : MonoBehaviour
    {
        private readonly List<AudioClip> clips = new List<AudioClip>();
        private AudioSystemHost host;
        private AudioMusicDirector music;
        private AudioVoiceDirector speech;
        private AudioPlaybackHandle last;
        public string LastResult { get; private set; } = "Ready";
        public AudioManager Manager
        {
            get
            {
                return host == null ? null : host.Manager;
            }
        }

        private void Start()
        {
            host = GetComponent<AudioSystemHost>();
            UnityAudioBackend backend = GetComponent<UnityAudioBackend>();
            RegisterTone(backend, "demo.click", 660f, 0.18f);
            RegisterTone(backend, "demo.voice", 330f, 1.5f);
            RegisterTone(backend, "demo.music.a", 130.81f, 2f);
            RegisterTone(backend, "demo.music.b", 164.81f, 2f);
            music = new AudioMusicDirector(Manager);
            speech = new AudioVoiceDirector(Manager);
        }

        private void LateUpdate()
        {
            music?.Tick(Time.unscaledDeltaTime);
            speech?.Tick(Time.unscaledDeltaTime);
        }

        [ContextMenu("Play two identical events")]
        public void PlayConcurrent()
        {
            if (Manager == null)
            {
                return;
            }
            for (int i = 0; i < 2; i++)
            {
                last = Manager.Play("demo.click", new AudioPlayOptions
                {
                    Channel = AudioChannel.UI,
                    Owner = this,
                    DebugName = "Independent callback " + i
                }, OnEnded);
            }
        }

        [ContextMenu("Play spatial sound at right")]
        public void PlaySpatial()
        {
            last = Manager.Play("demo.voice", new AudioPlayOptions
            {
                Spatial = true,
                Position = new Vector3(3f, 0f, 0f),
                Owner = this
            }, OnEnded);
        }

        public void PauseLast(bool paused)
        {
            Manager.SetPaused(last, paused);
        }

        [ContextMenu("Stop last instance")]
        public void StopLast()
        {
            Manager.Stop(last);
        }

        [ContextMenu("Music A")]
        public void MusicA()
        {
            music.TransitionTo("demo.music.a");
        }

        [ContextMenu("Music B")]
        public void MusicB()
        {
            music.TransitionTo("demo.music.b");
        }

        public void Speak()
        {
            bool accepted = speech.TryPlay("demo.voice", "Demo NPC", 10, true, 2f, out last, OnEnded, this);
            LastResult = accepted ? "Speech accepted" : "Speech rejected by priority/cooldown";
        }

        public void StopMusic()
        {
            music.Stop();
        }

        private void OnEnded(AudioPlaybackResult result)
        {
            LastResult = result.Handle + " | " + result.EventId + " | " + result.Reason;
            Debug.Log("Audio demo: " + LastResult, this);
        }

        private void RegisterTone(UnityAudioBackend backend, string id, float frequency, float duration)
        {
            const int rate = 22050;
            float[] samples = new float[Mathf.RoundToInt(rate * duration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float edge = Mathf.Min(1f, Mathf.Min(t, duration - t) * 40f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.15f * edge;
            }
            AudioClip clip = AudioClip.Create(id, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            clips.Add(clip);
            backend.Register(id, clip);
        }

        private void OnDestroy()
        {
            music?.Dispose();
            speech?.Dispose();
            Manager?.StopOwner(this);
            foreach (AudioClip clip in clips)
            {
                Destroy(clip);
            }
        }
    }
}
