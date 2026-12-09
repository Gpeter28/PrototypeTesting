using global::System;
using UnityEngine;

namespace Peter28.System.AudioSystem
{
    /// <summary>
    /// Backend boundary #2. One independent playback, never an event definition or shared emitter.
    /// Stop may be asynchronous; IsFinished must become true only when resource use has ended.
    /// Dispose must synchronously detach/stop this voice before its resource lease is released.
    /// IsFinished must remain false while paused. Methods run on the main thread.
    /// </summary>
    public abstract class AudioVoice : IDisposable
    {
        public abstract bool IsFinished { get; }
        public abstract void Play();
        public abstract void Pause();
        public abstract void Resume();
        public abstract void Stop();
        public abstract void Seek(float seconds);
        public abstract void SetVolume(float linearVolume);
        public abstract void SetPosition(Vector3 position);
        public abstract void Dispose();
    }
}
