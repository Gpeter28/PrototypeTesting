using global::System;
using UnityEngine;

namespace Peter28.System.CameraSystem
{
    public sealed class CameraTransition
    {
        private readonly Action<float> apply;
        private readonly float duration;
        private float elapsed;

        public bool IsComplete { get; private set; }
        public bool IsCancelled { get; private set; }

        public CameraTransition(float duration, Action<float> apply)
        {
            this.duration = Mathf.Max(0f, duration);
            this.apply = apply ?? throw new ArgumentNullException(nameof(apply));
            Tick(0f);
        }

        public void Tick(float deltaTime)
        {
            if (IsComplete || IsCancelled)
            {
                return;
            }
            elapsed += Mathf.Max(0f, deltaTime);
            float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
            apply(Mathf.SmoothStep(0f, 1f, t));
            IsComplete = t >= 1f;
        }

        public void Cancel()
        {
            IsCancelled = true;
        }
    }
}
