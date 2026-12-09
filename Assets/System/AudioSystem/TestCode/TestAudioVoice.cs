#if UNITY_EDITOR
using UnityEngine;

namespace Peter28.System.AudioSystem
{
    public sealed class TestAudioVoice : AudioVoice
    {
        public bool Finished;
        public bool Paused;
        public bool StopRequested;
        public bool DeferStop;
        public int DisposeCount;
        public float Volume;
        public float SeekPosition;
        public Vector3 Position;
        public override bool IsFinished
        {
            get
            {
                return Finished;
            }
        }

        public override void Play()
        {
        }

        public override void Pause()
        {
            Paused = true;
        }

        public override void Resume()
        {
            Paused = false;
        }

        public override void Stop()
        {
            StopRequested = true;
            Finished = !DeferStop;
        }

        public override void Seek(float seconds)
        {
            SeekPosition = seconds;
        }

        public override void SetVolume(float linearVolume)
        {
            Volume = linearVolume;
        }

        public override void SetPosition(Vector3 position)
        {
            Position = position;
        }

        public override void Dispose()
        {
            DisposeCount++;
            Finished = true;
        }
    }
}
#endif
