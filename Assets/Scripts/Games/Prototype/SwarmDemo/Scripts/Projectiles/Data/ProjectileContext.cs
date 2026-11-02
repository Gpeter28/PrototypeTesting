using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    // 出生时的只读快照。轨迹对象同样只读，可安全共享；可变状态在 ProjectileState 中。
    public readonly struct ProjectileContext
    {
        public Transform Owner { get; }
        public CombatTeam Team { get; }
        public float Damage { get; }
        public float Speed { get; }
        public float Lifetime { get; }
        public float MaxDistance { get; }
        public int Pierce { get; }
        public int SplitCount { get; }
        public int Generation { get; }
        public int FollowUpCount { get; }
        public float FollowUpDamage { get; }
        public IProjectileTrajectory Trajectory { get; }
        public Sprite Sprite { get; }
        public Color Tint { get; }
        public bool HasTintOverride { get; }
        public float SplitDamageMultiplier { get; }
        public float SplitSpread { get; }
        public Color SplitTint { get; }
        public Color FollowUpTint { get; }
        public float BlastRadius { get; }
        public Vector2? Size { get; }

        public ProjectileContext(Transform owner, CombatTeam team, float damage, float speed, float lifetime, float maxDistance,
            int pierce, int splitCount, int generation, IProjectileTrajectory trajectory, Sprite sprite = null,
            Color? tint = null, int followUpCount = 0, float followUpDamage = 0,
            float splitDamageMultiplier = .5f, float splitSpread = 50, Color? splitTint = null, Color? followUpTint = null,
            float blastRadius = 0, Vector2? size = null)
        {
            Owner = owner;
            Team = team;
            Damage = Mathf.Max(0, damage);
            Speed = Mathf.Max(0, speed);
            Lifetime = Mathf.Max(0, lifetime);
            MaxDistance = Mathf.Max(0, maxDistance);
            Pierce = Mathf.Max(0, pierce);
            SplitCount = Mathf.Max(0, splitCount);
            Generation = generation;
            Trajectory = trajectory;
            FollowUpCount = Mathf.Max(0, followUpCount);
            FollowUpDamage = Mathf.Max(0, followUpDamage);
            Sprite = sprite;
            Tint = tint ?? DemoVisuals.Cyan;
            HasTintOverride = tint.HasValue;
            SplitDamageMultiplier = splitDamageMultiplier;
            SplitSpread = splitSpread;
            SplitTint = splitTint ?? new Color(1, .83f, .38f);
            FollowUpTint = followUpTint ?? new Color(.55f, .7f, 1);
            BlastRadius = Mathf.Max(0, blastRadius);
            Size = size;
        }
    }
}
