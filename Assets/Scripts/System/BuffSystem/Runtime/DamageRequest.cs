using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public readonly struct DamageRequest
    {
        public float Amount { get; }
        public BuffSource Source { get; }
        public long BuffInstanceId { get; }

        public DamageRequest(float amount, BuffInstance buff)
        {
            Amount = amount;
            Source = buff.Source;
            BuffInstanceId = buff.InstanceId;
        }
    }
}

