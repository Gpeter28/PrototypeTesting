using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    [CreateAssetMenu(menuName = "Peter28/Buff System/Effects/Attribute Modifier")]
    public sealed class AttributeModifierEffectDefinition : BuffEffectDefinition
    {
        [SerializeField] private string attribute = "Attack";
        [SerializeField] private float flat;
        [SerializeField] private float percent = 0.2f;
        [SerializeField] private bool scaleWithStacks = true;

        public override BuffEffectRuntime CreateRuntime(BuffInstance buff)
        {
            return new AttributeModifierEffectRuntime(buff, attribute, flat, percent, scaleWithStacks);
        }

        public override void Validate()
        {
            if (string.IsNullOrWhiteSpace(attribute) || !float.IsFinite(flat) || !float.IsFinite(percent))
            {
                throw new ArgumentException("Invalid attribute configuration: " + name);
            }
        }
    }
}

