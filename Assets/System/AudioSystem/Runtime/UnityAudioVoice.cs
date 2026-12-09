using UnityEngine;

namespace Peter28.System.AudioSystem
{
    internal sealed class UnityAudioVoice : AudioVoice
    {
        private readonly UnityAudioBackend backend;
        private AudioSource source;
        private bool started;
        private bool paused;
        private bool stopped;

        public override bool IsFinished
        {
            get
            {
                return source == null || stopped || (started && !paused && !source.isPlaying);
            }
        }

        internal UnityAudioVoice(UnityAudioBackend backend, AudioSource source)
        {
            this.backend = backend;
            this.source = source;
        }

        public override void Play()
        {
            source.Play();
            started = true;
        }

        public override void Pause()
        {
            if (source == null || (started && !paused && !source.isPlaying))
            {
                stopped = true;
                return;
            }
            source.Pause();
            paused = true;
        }

        public override void Resume()
        {
            source.UnPause();
            paused = false;
        }

        public override void Stop()
        {
            if (source != null)
            {
                source.Stop();
            }
            stopped = true;
        }

        public override void Seek(float seconds)
        {
            if (source != null && source.clip != null)
            {
                float duration = source.clip.length;
                float target = source.loop ? Mathf.Repeat(seconds, duration) : seconds;
                source.time = Mathf.Clamp(target, 0f, Mathf.Max(0f, duration - 1f / source.clip.frequency));
            }
        }

        public override void SetVolume(float linearVolume)
        {
            if (source != null)
            {
                source.volume = Mathf.Clamp01(linearVolume);
            }
        }

        public override void SetPosition(Vector3 position)
        {
            if (source != null)
            {
                source.transform.position = position;
            }
        }

        public override void Dispose()
        {
            if (source == null)
            {
                return;
            }
            backend.Return(source);
            source = null;
        }
    }
}
