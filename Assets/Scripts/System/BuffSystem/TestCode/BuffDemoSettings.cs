using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    [CreateAssetMenu(menuName = "Peter28/Buff System/Test/Demo Settings")]
    public sealed class BuffDemoSettings : ScriptableObject
    {
        public float MaximumHealth = 1000f;
        public float BaseAttack = 100f;
        public BuffDefinition Poison;
        public BuffDefinition Empower;
        public BuffDefinition Flame;
    }
}

