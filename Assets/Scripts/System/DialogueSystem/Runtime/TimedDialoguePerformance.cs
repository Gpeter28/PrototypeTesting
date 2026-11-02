using global::System;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    public sealed class TimedDialoguePerformance : IDialoguePerformance
    {
        private readonly float duration;
        private Action<float> apply;
        private float elapsed;

        public TimedDialoguePerformance(float duration, Action<float> apply = null)
        {
            this.duration = Mathf.Max(0f, duration);
            this.apply = apply;
        }

        public bool Tick(float deltaTime)
        {
            elapsed += Mathf.Max(0f, deltaTime);
            float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
            apply?.Invoke(t);
            return t >= 1f;
        }

        public void Dispose()
        {
            apply = null;
        }
    }
}
