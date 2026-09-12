using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public sealed class BuffInstance
    {
        internal readonly List<BuffEffectRuntime> Effects = new List<BuffEffectRuntime>();
        internal readonly float Duration;
        internal readonly BuffStackMode StackMode;
        internal readonly BuffOverflowMode OverflowMode;
        internal readonly bool RefreshDuration;
        internal readonly int MaxStacks;

        public long InstanceId { get; }
        public BuffDefinition Definition { get; }
        public string BuffId { get; }
        public BuffComponent Owner { get; }
        public BuffSource Source { get; }
        public int StackCount { get; internal set; } = 1;
        public double ExpireTime { get; internal set; }
        public bool IsActive { get; internal set; } = true;
        public BuffRemovalReason? RemovalReason { get; internal set; }

        public double RemainingTime
        {
            get
            {
                return IsActive ? Math.Max(0d, ExpireTime - Owner.LogicTime) : 0d;
            }
        }

        internal BuffInstance(long id, BuffDefinition definition, BuffComponent owner, BuffSource source)
        {
            InstanceId = id;
            Definition = definition;
            BuffId = definition.BuffId;
            Owner = owner;
            Source = source;
            Duration = definition.Duration;
            StackMode = definition.StackMode;
            OverflowMode = definition.OverflowMode;
            RefreshDuration = definition.RefreshDuration;
            MaxStacks = definition.MaxStacks;
            ExpireTime = owner.LogicTime + Duration;
        }
    }
}

