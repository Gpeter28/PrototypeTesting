using global::System;

namespace Peter28.System.AudioSystem
{
    /// <summary>
    /// Latest request wins. The old music keeps playing while the replacement loads.
    /// Tick after AudioManager.Tick. A successful replacement crossfades in unscaled time.
    /// </summary>
    public sealed class AudioMusicDirector : IDisposable
    {
        private readonly AudioManager manager;
        private readonly global::System.Collections.Generic.List<AudioPlaybackSnapshot> snapshots =
            new global::System.Collections.Generic.List<AudioPlaybackSnapshot>();
        private AudioPlaybackHandle current;
        private AudioPlaybackHandle incoming;
        private AudioPlaybackHandle outgoing;
        private long generation;
        private float fadeSeconds;
        private float requestedFadeSeconds;
        private float fadeElapsed;
        private float outgoingStartVolume;
        private float currentVolume = 1f;
        private bool disposed;

        public AudioPlaybackHandle Current { get; private set; }
        public string LastError { get; private set; }

        public AudioMusicDirector(AudioManager manager)
        {
            this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
        }

        public void TransitionTo(string eventId, float crossfadeSeconds = 0.5f)
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(AudioMusicDirector));
            }
            long requestVersion = ++generation;
            StopIfActive(incoming);
            incoming = default;
            LastError = null;
            requestedFadeSeconds = UnityEngine.Mathf.Max(0f, crossfadeSeconds);
            incoming = manager.Play(eventId, new AudioPlayOptions
            {
                Channel = AudioChannel.Music,
                Loop = true,
                Volume = 0f,
                DebugName = "Music request " + requestVersion
            }, result =>
            {
                if (requestVersion != generation)
                {
                    return;
                }
                if (result.Reason == AudioEndReason.Failed)
                {
                    LastError = result.Error;
                }
            });
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (disposed)
            {
                return;
            }
            if (incoming.IsValid)
            {
                manager.GetSnapshots(snapshots);
                foreach (AudioPlaybackSnapshot snapshot in snapshots)
                {
                    if (snapshot.Handle.Equals(incoming) && snapshot.State == AudioPlaybackState.Playing)
                    {
                        StopIfActive(outgoing);
                        outgoing = current;
                        outgoingStartVolume = currentVolume;
                        current = incoming;
                        Current = current;
                        incoming = default;
                        currentVolume = 0f;
                        fadeSeconds = requestedFadeSeconds;
                        fadeElapsed = 0f;
                        break;
                    }
                }
                if (!manager.IsActive(incoming))
                {
                    incoming = default;
                }
            }
            fadeElapsed += UnityEngine.Mathf.Max(0f, unscaledDeltaTime);
            float t = fadeSeconds <= 0f ? 1f : UnityEngine.Mathf.Clamp01(fadeElapsed / fadeSeconds);
            if (manager.IsActive(current))
            {
                currentVolume = t;
                manager.SetVolume(current, currentVolume);
            }
            if (manager.IsActive(outgoing))
            {
                manager.SetVolume(outgoing, outgoingStartVolume * (1f - t));
                if (t >= 1f)
                {
                    StopIfActive(outgoing);
                    outgoing = default;
                }
            }
        }

        public void Stop()
        {
            generation++;
            StopIfActive(incoming);
            StopIfActive(current);
            StopIfActive(outgoing);
            incoming = default;
            current = default;
            outgoing = default;
            Current = default;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            Stop();
            disposed = true;
        }

        private void StopIfActive(AudioPlaybackHandle handle)
        {
            if (manager.IsActive(handle))
            {
                manager.Stop(handle);
            }
        }
    }
}
