using System.Collections.Generic;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class ProjectileState
    {
        public Vector2 Origin;
        public Vector2 InitialDirection;
        public Vector2 Position;
        public Vector2 Direction;
        public float Age;
        public float Distance;
        public int RemainingPierce;
        public bool SplitTriggered;
        public readonly HashSet<int> HitTargets = new HashSet<int>();
        public void Reset(SpawnRequest request)
        {
            Origin = Position = request.Position;
            InitialDirection = Direction = request.Direction;
            Age = Distance = 0;
            RemainingPierce = request.Context.Pierce;
            SplitTriggered = false;
            HitTargets.Clear();
            if (request.ExcludedTarget >= 0)
            {
                HitTargets.Add(request.ExcludedTarget);
            }
        }
    }
}
