using global::System;
using global::System.Collections.Generic;
using global::System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;

namespace Peter28.System.AudioSystem
{
    /// <summary>Native implementation. Only this backend knows AudioSource/AudioListener.</summary>
    public sealed class UnityAudioBackend : AudioBackend
    {
        [SerializeField] private UnityAudioEvent[] events = Array.Empty<UnityAudioEvent>();
        [SerializeField] private AudioListener listener;
        [SerializeField] private bool createListenerIfMissing = true;
        [SerializeField] private int maximumPooledSources = 32;
        [SerializeField] private AudioMixerGroup musicOutput;
        [SerializeField] private AudioMixerGroup sfxOutput;
        [SerializeField] private AudioMixerGroup voiceOutput;
        [SerializeField] private AudioMixerGroup ambientOutput;
        [SerializeField] private AudioMixerGroup uiOutput;
        private readonly Dictionary<string, UnityAudioEvent> catalog = new Dictionary<string, UnityAudioEvent>();
        private readonly List<UnityAudioLoad> loads = new List<UnityAudioLoad>();
        private readonly Stack<AudioSource> pool = new Stack<AudioSource>();
        private readonly HashSet<AudioSource> sources = new HashSet<AudioSource>();
        private GameObject createdListener;
        private bool initialized;

        public int SourceCount
        {
            get
            {
                return sources.Count;
            }
        }

        public override void Initialize()
        {
            if (initialized)
            {
                throw new InvalidOperationException("A backend may have only one AudioManager owner");
            }
            foreach (UnityAudioEvent entry in events)
            {
                ValidateAndRegister(entry);
            }
            if (listener == null)
            {
                AudioListener[] listeners = FindObjectsByType<AudioListener>();
                foreach (AudioListener candidate in listeners)
                {
                    if (candidate.isActiveAndEnabled)
                    {
                        listener = candidate;
                        break;
                    }
                }
            }
            if (listener == null && createListenerIfMissing)
            {
                createdListener = new GameObject("AudioSystem Listener");
                createdListener.transform.SetParent(transform, false);
                listener = createdListener.AddComponent<AudioListener>();
            }
            initialized = true;
        }

        public void Register(string eventId, AudioClip clip)
        {
            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }
            ValidateAndRegister(new UnityAudioEvent
            {
                Id = eventId,
                Clip = clip
            });
        }

        public void RegisterResources(string eventId, string resourcesPath)
        {
            ValidateAndRegister(new UnityAudioEvent
            {
                Id = eventId,
                ResourcesPath = resourcesPath
            });
        }

        public override Task<object> LoadAsync(string eventId)
        {
            if (!initialized)
            {
                return Task.FromException<object>(new InvalidOperationException("Backend not initialized"));
            }
            if (!catalog.TryGetValue(eventId, out UnityAudioEvent entry))
            {
                return Task.FromException<object>(new ArgumentException("Unknown audio event: " + eventId));
            }
            if (entry.Clip != null)
            {
                return Task.FromResult<object>(entry.Clip);
            }
            UnityAudioLoad load = new UnityAudioLoad
            {
                Request = Resources.LoadAsync<AudioClip>(entry.ResourcesPath),
                Completion = new TaskCompletionSource<object>()
            };
            loads.Add(load);
            return load.Completion.Task;
        }

        public override void Release(object resource)
        {
            // Drop manager ownership only. Resources assets may also be held by other systems.
            // Do not globally UnloadAsset here; unload unused assets at an explicit scene boundary.
        }

        public override AudioVoice CreateVoice(object resource, AudioPlayOptions options)
        {
            if (!initialized || !(resource is AudioClip clip) || clip == null)
            {
                throw new InvalidOperationException("Expected a live AudioClip on an initialized backend");
            }
            AudioSource source = null;
            while (pool.Count > 0 && source == null)
            {
                source = pool.Pop();
            }
            if (source == null)
            {
                GameObject emitter = new GameObject("AudioSystem Voice");
                emitter.transform.SetParent(transform, false);
                source = emitter.AddComponent<AudioSource>();
                sources.Add(source);
            }
            source.gameObject.SetActive(true);
            source.name = "Audio " + clip.name;
            source.playOnAwake = false;
            source.clip = clip;
            source.loop = options.Loop;
            source.pitch = options.Pitch;
            source.spatialBlend = options.Spatial ? 1f : 0f;
            source.minDistance = Mathf.Max(0.01f, options.MinDistance);
            source.maxDistance = Mathf.Max(source.minDistance, options.MaxDistance);
            source.priority = Mathf.Clamp(options.Priority, 0, 256);
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.dopplerLevel = 0f;
            source.ignoreListenerPause = true;
            source.outputAudioMixerGroup = GetOutput(options.Channel);
            return new UnityAudioVoice(this, source);
        }

        public override void Shutdown()
        {
            if (!initialized)
            {
                return;
            }
            initialized = false;
            foreach (UnityAudioLoad load in loads)
            {
                load.Completion.TrySetCanceled();
            }
            loads.Clear();
            foreach (AudioSource source in sources)
            {
                if (source != null)
                {
                    source.Stop();
                    source.clip = null;
                    DestroyOwned(source.gameObject);
                }
            }
            sources.Clear();
            pool.Clear();
            if (createdListener != null)
            {
                DestroyOwned(createdListener);
                createdListener = null;
                listener = null;
            }
        }

        internal void Return(AudioSource source)
        {
            if (source == null)
            {
                return;
            }
            source.Stop();
            source.clip = null;
            source.outputAudioMixerGroup = null;
            if (!initialized || pool.Count >= maximumPooledSources)
            {
                sources.Remove(source);
                DestroyOwned(source.gameObject);
                return;
            }
            source.gameObject.SetActive(false);
            pool.Push(source);
        }

        private void Update()
        {
            for (int i = loads.Count - 1; i >= 0; i--)
            {
                UnityAudioLoad load = loads[i];
                if (!load.Request.isDone)
                {
                    continue;
                }
                loads.RemoveAt(i);
                if (load.Request.asset is AudioClip clip)
                {
                    load.Completion.TrySetResult(clip);
                }
                else
                {
                    load.Completion.TrySetException(new InvalidOperationException("AudioClip Resources load failed"));
                }
            }
        }

        private void OnDestroy()
        {
            Shutdown();
        }

        private void ValidateAndRegister(UnityAudioEvent entry)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.Id) ||
                (entry.Clip == null && string.IsNullOrWhiteSpace(entry.ResourcesPath)))
            {
                throw new ArgumentException("Audio events need a unique ID and a Clip or Resources path");
            }
            if (!catalog.TryAdd(entry.Id, entry))
            {
                throw new ArgumentException("Duplicate audio event ID: " + entry.Id);
            }
        }

        private AudioMixerGroup GetOutput(AudioChannel channel)
        {
            switch (channel)
            {
                case AudioChannel.Music:
                    return musicOutput;
                case AudioChannel.Voice:
                    return voiceOutput;
                case AudioChannel.Ambient:
                    return ambientOutput;
                case AudioChannel.UI:
                    return uiOutput;
                default:
                    return sfxOutput;
            }
        }

        private static void DestroyOwned(UnityEngine.Object target)
        {
            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }
    }
}
