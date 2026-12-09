using global::System;
using UnityEngine;

namespace Peter28.System.SkillSystem
{
    [Serializable]
    public sealed class SkillHitFrame
    {
        [Min(0)] public int Frame;
        [Min(0f)] public float Damage = 10f;
        [Min(0.001f)] public float Radius = 0.75f;
        public Vector3 Offset;
    }
}
