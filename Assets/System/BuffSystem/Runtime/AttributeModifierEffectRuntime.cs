using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public sealed class AttributeModifierEffectRuntime : BuffEffectRuntime
    {
        private readonly string attribute;
        private readonly float flat;
        private readonly float percent;
        private readonly bool scale;
        private IAttributeModifierReceiver receiver;
        private long handle;
        private bool registered;

        public AttributeModifierEffectRuntime(BuffInstance buff, string attribute, float flat, float percent, bool scale) : base(buff)
        {
            this.attribute = attribute;
            this.flat = flat;
            this.percent = percent;
            this.scale = scale;
        }

        public override void OnApply()
        {
            receiver = Buff.Owner.AttributeReceiver;
            if (receiver == null)
            {
                throw new InvalidOperationException("Attribute effect requires IAttributeModifierReceiver.");
            }

            int count = scale ? Buff.StackCount : 1;
            handle = receiver.AddModifier(attribute, flat * count, percent * count);
            registered = true;
        }

        public override void OnStackChanged()
        {
            int count = scale ? Buff.StackCount : 1;
            receiver.UpdateModifier(handle, flat * count, percent * count);
        }

        public override void OnRemove(BuffRemovalReason reason)
        {
            if (registered)
            {
                registered = false;
                receiver.RemoveModifier(handle);
            }
        }
    }
}

