using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public interface IAttributeModifierReceiver
    {
        long AddModifier(string attribute, float flat, float percent);
        void UpdateModifier(long handle, float flat, float percent);
        void RemoveModifier(long handle);
    }
}

