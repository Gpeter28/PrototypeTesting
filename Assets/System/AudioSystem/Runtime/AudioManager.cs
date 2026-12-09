using global::System;
using global::System.Collections.Generic;
using global::System.Threading;
using UnityEngine;

namespace Peter28.System.AudioSystem
{
    /// <summary>
    /// Backend-independent instance/lease lifecycle. Call Tick once per frame with unscaled delta.
    /// Public operations are main-thread only. Callbacks are deferred to Tick (or Dispose),
    /// after internal cleanup, and are delivered exactly once, including failures/cancellations.
    /// </summary>
    public sealed class AudioManager : IDisposable
    {
        private static long nextId;
        private readonly AudioBackend backend;
        private readonly int threadId;
        private readonly Dictionary<long, AudioPlaybackEntry> playbacks = new Dictionary<long, AudioPlaybackEntry>();
        private readonly Dictionary<string, AudioResourceEntry> resources = new Dictionary<string, AudioResourceEntry>();
        private readonly Dictionary<AudioChannel, float> channelVolumes = new Dictionary<AudioChannel, float>();
        private readonly HashSet<AudioChannel> pausedChannels = new HashSet<AudioChannel>();
        private readonly List<AudioPlaybackEntry> playbackBuffer = new List<AudioPlaybackEntry>();
        private readonly List<string> resourceBuffer = new List<string>();
        private readonly Queue<Action> notifications = new Queue<Action>();
        private float clock;
        private float masterVolume = 1f;
        private bool disposed;
        private bool ticking;

        public float ResourceIdleSeconds { get; set; } = 5f;
        public int MaxActiveRequests { get; set; } = 128;
        public int ActiveCount
        {
            get
            {
                return playbacks.Count;
            }
        }
        public int CachedResourceCount
        {
            get
            {
                return resources.Count;
            }
        }

        public AudioManager(AudioBackend backend)
        {
            if (backend == null)
            {
                throw new ArgumentNullException(nameof(backend));
            }
            this.backend = backend;
            threadId = Thread.CurrentThread.ManagedThreadId;
            backend.Initialize();
        }

        public AudioPlaybackHandle Play(string eventId, AudioPlayOptions options = null,
            Action<AudioPlaybackResult> onEnded = null)
        {
            EnsureAlive();
            AudioPlaybackHandle handle = new AudioPlaybackHandle(Interlocked.Increment(ref nextId));
            if (string.IsNullOrWhiteSpace(eventId) || playbacks.Count >= MaxActiveRequests)
            {
                Notify(onEnded, new AudioPlaybackResult(handle, eventId, AudioEndReason.Failed,
                    "Empty event ID or active request budget exceeded"));
                return handle;
            }
            AudioPlayOptions copy = (options ?? new AudioPlayOptions()).Copy();
            copy.Volume = Mathf.Clamp01(copy.Volume);
            copy.Pitch = Mathf.Clamp(copy.Pitch, 0.01f, 3f);
            AudioPlaybackEntry entry = new AudioPlaybackEntry
            {
                Handle = handle,
                EventId = eventId,
                Options = copy,
                Resource = Acquire(eventId),
                State = AudioPlaybackState.Loading,
                HasOwner = copy.Owner != null,
                HasFollow = copy.Follow != null,
                CreatedAt = clock,
                Callback = onEnded
            };
            playbacks.Add(handle.Id, entry);
            return handle;
        }

        public AudioResourceLease Preload(string eventId)
        {
            EnsureAlive();
            if (string.IsNullOrWhiteSpace(eventId))
            {
                throw new ArgumentException("Event ID is required", nameof(eventId));
            }
            Acquire(eventId);
            return new AudioResourceLease(this, eventId);
        }

        public bool IsActive(AudioPlaybackHandle handle)
        {
            CheckThread();
            return playbacks.ContainsKey(handle.Id);
        }

        public bool Stop(AudioPlaybackHandle handle)
        {
            EnsureAlive();
            if (!playbacks.TryGetValue(handle.Id, out AudioPlaybackEntry entry))
            {
                return false;
            }
            RequestStop(entry, entry.Voice == null ? AudioEndReason.Cancelled : AudioEndReason.Stopped);
            return true;
        }

        public void StopChannel(AudioChannel channel)
        {
            EnsureAlive();
            CopyPlaybacks();
            foreach (AudioPlaybackEntry entry in playbackBuffer)
            {
                if (entry.Options.Channel == channel)
                {
                    RequestStop(entry, entry.Voice == null ? AudioEndReason.Cancelled : AudioEndReason.Stopped);
                }
            }
        }

        public void StopOwner(UnityEngine.Object owner)
        {
            EnsureAlive();
            CopyPlaybacks();
            foreach (AudioPlaybackEntry entry in playbackBuffer)
            {
                if (entry.HasOwner && ReferenceEquals(entry.Options.Owner, owner))
                {
                    RequestStop(entry, AudioEndReason.OwnerDestroyed);
                }
            }
        }

        public void SetPaused(AudioPlaybackHandle handle, bool paused)
        {
            EnsureAlive();
            if (playbacks.TryGetValue(handle.Id, out AudioPlaybackEntry entry))
            {
                entry.WantsPause = paused;
                ApplyPause(entry);
            }
        }

        public void SetChannelPaused(AudioChannel channel, bool paused)
        {
            EnsureAlive();
            if (paused)
            {
                pausedChannels.Add(channel);
            }
            else
            {
                pausedChannels.Remove(channel);
            }
            foreach (AudioPlaybackEntry entry in playbacks.Values)
            {
                if (entry.Options.Channel == channel)
                {
                    ApplyPause(entry);
                }
            }
        }

        public void Seek(AudioPlaybackHandle handle, float seconds)
        {
            EnsureAlive();
            if (playbacks.TryGetValue(handle.Id, out AudioPlaybackEntry entry))
            {
                entry.SeekSeconds = Mathf.Max(0f, seconds);
                entry.Voice?.Seek(entry.SeekSeconds);
            }
        }

        public void SetVolume(AudioPlaybackHandle handle, float volume)
        {
            EnsureAlive();
            if (playbacks.TryGetValue(handle.Id, out AudioPlaybackEntry entry))
            {
                entry.Options.Volume = Mathf.Clamp01(volume);
                ApplyVolume(entry);
            }
        }

        public void SetMasterVolume(float volume)
        {
            EnsureAlive();
            masterVolume = Mathf.Clamp01(volume);
            ApplyAllVolumes();
        }

        public void SetChannelVolume(AudioChannel channel, float volume)
        {
            EnsureAlive();
            channelVolumes[channel] = Mathf.Clamp01(volume);
            ApplyAllVolumes();
        }

        public void GetSnapshots(List<AudioPlaybackSnapshot> output)
        {
            CheckThread();
            output.Clear();
            foreach (AudioPlaybackEntry entry in playbacks.Values)
            {
                output.Add(new AudioPlaybackSnapshot(entry.Handle, entry.EventId, entry.Options.DebugName,
                    entry.Options.Channel, entry.State, clock - entry.CreatedAt));
            }
        }

        public void GetResourceSnapshots(List<AudioResourceSnapshot> output)
        {
            CheckThread();
            output.Clear();
            foreach (KeyValuePair<string, AudioResourceEntry> pair in resources)
            {
                AudioResourceEntry entry = pair.Value;
                output.Add(new AudioResourceSnapshot(pair.Key, entry.References,
                    entry.Load != null, entry.Resource != null, entry.Error));
            }
        }

        public void Tick(float unscaledDeltaTime)
        {
            EnsureAlive();
            if (ticking)
            {
                throw new InvalidOperationException("AudioManager.Tick is not reentrant");
            }
            ticking = true;
            try
            {
                clock += Mathf.Max(0f, unscaledDeltaTime);
                PollResources();
                CopyPlaybacks();
                foreach (AudioPlaybackEntry entry in playbackBuffer)
                {
                    try
                    {
                        Advance(entry);
                    }
                    catch (Exception exception)
                    {
                        Finalize(entry, AudioEndReason.Failed, exception.Message);
                    }
                }
                EvictIdleResources();
                DispatchNotifications();
            }
            finally
            {
                ticking = false;
            }
        }

        public void Dispose()
        {
            CheckThread();
            if (disposed)
            {
                return;
            }
            PollResources();
            disposed = true;
            // Use a local array: a callback can dispose the manager during Tick.
            AudioPlaybackEntry[] remaining = new AudioPlaybackEntry[playbacks.Count];
            playbacks.Values.CopyTo(remaining, 0);
            foreach (AudioPlaybackEntry entry in remaining)
            {
                Finalize(entry, AudioEndReason.Shutdown);
            }
            foreach (AudioResourceEntry entry in resources.Values)
            {
                if (entry.Resource != null)
                {
                    SafeRelease(entry.Resource);
                }
            }
            resources.Clear();
            backend.Shutdown();
            DispatchNotifications();
        }

        internal bool IsResourceReady(string eventId)
        {
            CheckThread();
            return resources.TryGetValue(eventId, out AudioResourceEntry entry) && entry.Resource != null;
        }

        internal string GetResourceError(string eventId)
        {
            CheckThread();
            return resources.TryGetValue(eventId, out AudioResourceEntry entry) ? entry.Error : "Manager shut down";
        }

        internal void ReleasePreload(string eventId)
        {
            CheckThread();
            if (resources.TryGetValue(eventId, out AudioResourceEntry entry))
            {
                ReleaseReference(entry);
            }
        }

        private AudioResourceEntry Acquire(string eventId)
        {
            if (!resources.TryGetValue(eventId, out AudioResourceEntry entry))
            {
                entry = new AudioResourceEntry();
                resources.Add(eventId, entry);
                try
                {
                    entry.Load = backend.LoadAsync(eventId);
                    if (entry.Load == null)
                    {
                        entry.Error = "Backend returned a null load task";
                    }
                }
                catch (Exception exception)
                {
                    entry.Error = exception.Message;
                }
            }
            entry.References++;
            return entry;
        }

        private void PollResources()
        {
            foreach (AudioResourceEntry entry in resources.Values)
            {
                if (entry.Load == null || !entry.Load.IsCompleted)
                {
                    continue;
                }
                if (entry.Load.IsCanceled)
                {
                    entry.Error = "Backend load cancelled";
                }
                else if (entry.Load.IsFaulted)
                {
                    entry.Error = entry.Load.Exception.GetBaseException().Message;
                }
                else
                {
                    entry.Resource = entry.Load.Result;
                    if (entry.Resource == null)
                    {
                        entry.Error = "Backend returned a null resource";
                    }
                }
                entry.Load = null;
            }
        }

        private void Advance(AudioPlaybackEntry entry)
        {
            if (!playbacks.ContainsKey(entry.Handle.Id))
            {
                return;
            }
            if (entry.State == AudioPlaybackState.Stopping)
            {
                if (entry.Voice.IsFinished)
                {
                    Finalize(entry, entry.StopReason);
                }
                return;
            }
            if (entry.HasOwner && entry.Options.Owner == null)
            {
                RequestStop(entry, AudioEndReason.OwnerDestroyed);
                return;
            }
            if (entry.Voice == null)
            {
                if (entry.Options.MaxStartDelay >= 0f && clock - entry.CreatedAt > entry.Options.MaxStartDelay)
                {
                    Finalize(entry, AudioEndReason.Expired);
                    return;
                }
                if (entry.Resource.Error != null)
                {
                    Finalize(entry, AudioEndReason.Failed, entry.Resource.Error);
                    return;
                }
                if (entry.Resource.Resource == null)
                {
                    return;
                }
                entry.Voice = backend.CreateVoice(entry.Resource.Resource, entry.Options.Copy());
                if (entry.Voice == null)
                {
                    throw new InvalidOperationException("Backend returned a null voice");
                }
                ApplyVolume(entry);
                UpdatePosition(entry);
                entry.Voice.Play();
                if (entry.SeekSeconds > 0f)
                {
                    entry.Voice.Seek(entry.SeekSeconds);
                }
                entry.State = AudioPlaybackState.Playing;
                ApplyPause(entry);
            }
            else
            {
                UpdatePosition(entry);
                if (entry.Voice.IsFinished)
                {
                    Finalize(entry, AudioEndReason.Completed);
                }
            }
        }

        private void RequestStop(AudioPlaybackEntry entry, AudioEndReason reason)
        {
            if (!playbacks.ContainsKey(entry.Handle.Id) || entry.State == AudioPlaybackState.Stopping)
            {
                return;
            }
            if (entry.Voice == null)
            {
                Finalize(entry, reason);
                return;
            }
            entry.State = AudioPlaybackState.Stopping;
            entry.StopReason = reason;
            try
            {
                entry.Voice.Stop();
                if (entry.Voice.IsFinished)
                {
                    Finalize(entry, reason);
                }
            }
            catch (Exception exception)
            {
                Finalize(entry, AudioEndReason.Failed, exception.Message);
            }
        }

        private void Finalize(AudioPlaybackEntry entry, AudioEndReason reason, string error = null)
        {
            if (!playbacks.Remove(entry.Handle.Id))
            {
                return;
            }
            try
            {
                entry.Voice?.Dispose();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            ReleaseReference(entry.Resource);
            Notify(entry.Callback, new AudioPlaybackResult(entry.Handle, entry.EventId, reason, error));
        }

        private void ReleaseReference(AudioResourceEntry entry)
        {
            entry.References--;
            if (entry.References == 0)
            {
                entry.IdleSince = clock;
            }
        }

        private void EvictIdleResources()
        {
            resourceBuffer.Clear();
            foreach (KeyValuePair<string, AudioResourceEntry> pair in resources)
            {
                AudioResourceEntry entry = pair.Value;
                if (entry.References == 0 && entry.Load == null &&
                    (entry.Error != null || clock - entry.IdleSince >= ResourceIdleSeconds))
                {
                    resourceBuffer.Add(pair.Key);
                }
            }
            foreach (string id in resourceBuffer)
            {
                AudioResourceEntry entry = resources[id];
                resources.Remove(id);
                if (entry.Resource != null)
                {
                    SafeRelease(entry.Resource);
                }
            }
        }

        private void SafeRelease(object resource)
        {
            try
            {
                backend.Release(resource);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private void ApplyPause(AudioPlaybackEntry entry)
        {
            if (entry.Voice == null || entry.State == AudioPlaybackState.Stopping)
            {
                return;
            }
            bool paused = entry.WantsPause || pausedChannels.Contains(entry.Options.Channel);
            if (paused && entry.State != AudioPlaybackState.Paused)
            {
                entry.Voice.Pause();
                entry.State = AudioPlaybackState.Paused;
            }
            else if (!paused && entry.State == AudioPlaybackState.Paused)
            {
                entry.Voice.Resume();
                entry.State = AudioPlaybackState.Playing;
            }
        }

        private void ApplyVolume(AudioPlaybackEntry entry)
        {
            float channel = channelVolumes.TryGetValue(entry.Options.Channel, out float value) ? value : 1f;
            entry.Voice?.SetVolume(entry.Options.Volume * channel * masterVolume);
        }

        private void ApplyAllVolumes()
        {
            foreach (AudioPlaybackEntry entry in playbacks.Values)
            {
                ApplyVolume(entry);
            }
        }

        private void UpdatePosition(AudioPlaybackEntry entry)
        {
            if (entry.HasFollow && entry.Options.Follow != null)
            {
                entry.Options.Position = entry.Options.Follow.position;
            }
            entry.Voice.SetPosition(entry.Options.Position);
        }

        private void CopyPlaybacks()
        {
            playbackBuffer.Clear();
            playbackBuffer.AddRange(playbacks.Values);
        }

        private void Notify(Action<AudioPlaybackResult> callback, AudioPlaybackResult result)
        {
            if (callback != null)
            {
                notifications.Enqueue(() => callback(result));
            }
        }

        private void DispatchNotifications()
        {
            // A callback can enqueue another result; defer new notifications to the next Tick.
            int count = notifications.Count;
            for (int i = 0; i < count && notifications.Count > 0; i++)
            {
                Action callback = notifications.Dequeue();
                try
                {
                    callback();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        private void CheckThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != threadId)
            {
                throw new InvalidOperationException("AudioManager must be used on its creating/main thread");
            }
        }

        private void EnsureAlive()
        {
            CheckThread();
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(AudioManager));
            }
        }
    }
}
