using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.AudioSystem
{
    /// <summary>One foreground speech slot: priority, interruptibility and speaker cooldown.</summary>
    public sealed class AudioVoiceDirector : IDisposable
    {
        private readonly AudioManager manager;
        private readonly Dictionary<string, float> cooldowns = new Dictionary<string, float>();
        private AudioPlaybackHandle current;
        private int currentPriority;
        private bool currentInterruptible;
        private float clock;
        private bool disposed;

        public AudioVoiceDirector(AudioManager manager)
        {
            this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
        }

        public bool TryPlay(string eventId, string speaker, int priority, bool interruptible,
            float cooldownSeconds, out AudioPlaybackHandle handle, Action<AudioPlaybackResult> onEnded = null,
            UnityEngine.Object owner = null)
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(AudioVoiceDirector));
            }
            handle = default;
            if (string.IsNullOrWhiteSpace(speaker) ||
                (cooldowns.TryGetValue(speaker, out float until) && clock < until))
            {
                return false;
            }
            if (manager.IsActive(current))
            {
                if (!currentInterruptible || priority <= currentPriority)
                {
                    return false;
                }
                // Wait for an asynchronous backend stop acknowledgement before admitting speech.
                manager.Stop(current);
                if (manager.IsActive(current))
                {
                    return false;
                }
            }
            current = manager.Play(eventId, new AudioPlayOptions
            {
                Channel = AudioChannel.Voice,
                Owner = owner,
                DebugName = "Speaker: " + speaker
            }, onEnded);
            currentPriority = priority;
            currentInterruptible = interruptible;
            cooldowns[speaker] = clock + Mathf.Max(0f, cooldownSeconds);
            handle = current;
            return true;
        }

        public void Tick(float unscaledDeltaTime)
        {
            clock += Mathf.Max(0f, unscaledDeltaTime);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            if (manager.IsActive(current))
            {
                manager.Stop(current);
            }
            cooldowns.Clear();
        }
    }
}
