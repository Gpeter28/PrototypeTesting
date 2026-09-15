using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    [CreateAssetMenu(menuName = "Peter28/Buff System/Effects/DOT Damage")]
    public sealed class DotDamageEffectDefinition : BuffEffectDefinition
    {
        [SerializeField, Min(0.001f)] private float interval = 1f;
        [SerializeField, Min(0f)] private float damage = 10f;
        [SerializeField] private bool scaleWithStacks = true;
        [SerializeField] private bool immediate;

        public override BuffEffectRuntime CreateRuntime(BuffInstance buff)
        {
            return new DotDamageEffectRuntime(buff, interval, damage, scaleWithStacks, immediate);
        }

        public override void Validate()
        {
            if (!float.IsFinite(interval) || interval <= 0f || !float.IsFinite(damage) || damage < 0f)
            {
                throw new ArgumentException("Invalid DOT configuration: " + name);
            }
        }
    }
}

