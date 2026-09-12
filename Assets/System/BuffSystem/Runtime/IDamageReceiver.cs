using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public interface IDamageReceiver
    {
        bool IsAlive { get; }
        void ReceiveDamage(DamageRequest request);
    }
}

