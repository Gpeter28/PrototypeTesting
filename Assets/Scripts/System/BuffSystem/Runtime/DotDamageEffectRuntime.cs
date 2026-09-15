using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public sealed class DotDamageEffectRuntime : PeriodicDamageEffectRuntime
    {
        public DotDamageEffectRuntime(BuffInstance buff, float interval, float damage, bool scale, bool immediate) : base(buff, interval, damage, scale, immediate)
        {
        }

        public override void OnApply()
        {
            if (Buff.Owner.DamageReceiver == null)
            {
                throw new InvalidOperationException("DOT requires IDamageReceiver.");
            }
        }

        protected override void DealDamage(float amount)
        {
            IDamageReceiver receiver = Buff.Owner.DamageReceiver;
            if (receiver.IsAlive)
            {
                receiver.ReceiveDamage(new DamageRequest(amount, Buff));
            }
        }
    }
}

