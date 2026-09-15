using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    [CreateAssetMenu(menuName = "Peter28/Buff System/Effects/Periodic Area Damage")]
    public sealed class PeriodicAreaDamageEffectDefinition : BuffEffectDefinition
    {
        [SerializeField, Min(0.001f)] private float interval = 1f;
        [SerializeField, Min(0f)] private float damage = 10f;
        [SerializeField, Min(0.001f)] private float radius = 3f;
        [SerializeField] private LayerMask layers = -1;
        [SerializeField] private bool scaleWithStacks = true;
        [SerializeField] private bool immediate;

        public override BuffEffectRuntime CreateRuntime(BuffInstance buff)
        {
            return new PeriodicAreaDamageEffectRuntime(buff, interval, damage, scaleWithStacks, immediate, radius, layers);
        }

        public override void Validate()
        {
            if (!float.IsFinite(interval) || interval <= 0f || !float.IsFinite(damage) || damage < 0f || !float.IsFinite(radius) || radius <= 0f)
            {
                throw new ArgumentException("Invalid AOE configuration: " + name);
            }
        }
    }
}

