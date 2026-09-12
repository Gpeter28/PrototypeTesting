using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public abstract class PeriodicDamageEffectRuntime : BuffEffectRuntime
    {
        private readonly double interval;
        private readonly float damage;
        private readonly bool scaleWithStacks;

        protected PeriodicDamageEffectRuntime(BuffInstance buff, float interval, float damage, bool scaleWithStacks, bool immediate) : base(buff)
        {
            this.interval = interval;
            this.damage = damage;
            this.scaleWithStacks = scaleWithStacks;
            NextTick = buff.Owner.LogicTime + (immediate ? 0d : interval);
        }

        public sealed override void Tick()
        {
            NextTick += interval;
            DealDamage(damage * (scaleWithStacks ? Buff.StackCount : 1));
        }

        protected abstract void DealDamage(float amount);
    }
}

