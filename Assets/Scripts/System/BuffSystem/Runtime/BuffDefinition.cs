using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    [CreateAssetMenu(menuName = "Peter28/Buff System/Buff")]
    public sealed class BuffDefinition : ScriptableObject
    {
        [SerializeField] private string buffId;
        [SerializeField, Min(0.001f)] private float duration = 5f;
        [SerializeField] private BuffStackMode stackMode = BuffStackMode.Stack;
        [SerializeField, Min(1)] private int maxStacks = 3;
        [SerializeField] private bool refreshDuration = true;
        [SerializeField] private BuffOverflowMode overflowMode = BuffOverflowMode.Refresh;
        [SerializeField] private BuffEffectDefinition[] effects = new BuffEffectDefinition[0];

        public string BuffId
        {
            get
            {
                return buffId;
            }
        }

        internal float Duration
        {
            get
            {
                return duration;
            }
        }

        internal BuffStackMode StackMode
        {
            get
            {
                return stackMode;
            }
        }

        internal int MaxStacks
        {
            get
            {
                return maxStacks;
            }
        }

        internal bool RefreshDuration
        {
            get
            {
                return refreshDuration;
            }
        }

        internal BuffOverflowMode OverflowMode
        {
            get
            {
                return overflowMode;
            }
        }

        internal BuffEffectDefinition[] Effects
        {
            get
            {
                return effects;
            }
        }

        internal void Validate()
        {
            if (string.IsNullOrWhiteSpace(buffId) || !float.IsFinite(duration) || duration <= 0f || maxStacks < 1 || effects == null)
            {
                throw new ArgumentException("Invalid Buff definition: " + name);
            }

            foreach (BuffEffectDefinition effect in effects)
            {
                if (effect == null)
                {
                    throw new ArgumentException("Null Buff effect: " + name);
                }

                effect.Validate();
            }

            if (overflowMode == BuffOverflowMode.ReplaceEarliest && stackMode != BuffStackMode.Independent)
            {
                throw new ArgumentException("ReplaceEarliest requires Independent stacking: " + name);
            }
        }
    }
}
