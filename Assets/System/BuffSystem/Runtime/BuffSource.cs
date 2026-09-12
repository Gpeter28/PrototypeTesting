using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    public readonly struct BuffSource
    {
        public long Id { get; }
        public GameObject Actor { get; }

        public BuffSource(long id, GameObject actor = null)
        {
            Id = id;
            Actor = actor;
        }
    }
}

