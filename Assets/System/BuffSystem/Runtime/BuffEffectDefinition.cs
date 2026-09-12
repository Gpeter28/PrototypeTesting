using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public abstract class BuffEffectDefinition : ScriptableObject
    {
        public abstract BuffEffectRuntime CreateRuntime(BuffInstance buff);
        public abstract void Validate();
    }
}

