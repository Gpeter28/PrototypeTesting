using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public sealed class PeriodicAreaDamageEffectRuntime : PeriodicDamageEffectRuntime
    {
        private readonly float radius;
        private readonly LayerMask layers;
        private readonly List<IDamageReceiver> targets = new List<IDamageReceiver>();
        private readonly HashSet<IDamageReceiver> visited = new HashSet<IDamageReceiver>();

        public PeriodicAreaDamageEffectRuntime(BuffInstance buff, float interval, float damage, bool scale, bool immediate, float radius, LayerMask layers) : base(buff, interval, damage, scale, immediate)
        {
            this.radius = radius;
            this.layers = layers;
        }

        public override void OnApply()
        {
            if (Buff.Owner.AreaQuery == null)
            {
                throw new InvalidOperationException("AOE requires IAreaDamageQuery.");
            }
        }

        protected override void DealDamage(float amount)
        {
            targets.Clear();
            visited.Clear();
            Buff.Owner.AreaQuery.FindTargets(Buff.Owner.transform.position, radius, layers, Buff, targets);
            foreach (IDamageReceiver target in targets)
            {
                if (!Buff.IsActive)
                {
                    break;
                }

                if (target != null && visited.Add(target) && target.IsAlive)
                {
                    target.ReceiveDamage(new DamageRequest(amount, Buff));
                }
            }
        }
    }
}

