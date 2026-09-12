using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public interface IAreaDamageQuery
    {
        void FindTargets(Vector3 center, float radius, LayerMask layers, BuffInstance buff, List<IDamageReceiver> results);
    }
}

