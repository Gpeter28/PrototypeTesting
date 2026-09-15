using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public abstract class BuffEffectRuntime
    {
        protected BuffInstance Buff { get; }
        public double NextTick { get; protected set; } = double.PositiveInfinity;

        protected BuffEffectRuntime(BuffInstance buff)
        {
            Buff = buff;
        }

        public virtual void OnApply()
        {
        }

        public virtual void OnStackChanged()
        {
        }

        public virtual void Tick()
        {
        }

        public virtual void OnRemove(BuffRemovalReason reason)
        {
        }
    }
}

