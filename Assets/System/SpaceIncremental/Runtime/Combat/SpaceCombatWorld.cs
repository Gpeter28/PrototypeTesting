using global::System;
using global::System.Collections.Generic;
using global::System.Threading;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Peter28.System.SpaceIncremental
{
    /// <summary>
    /// Owns an isolated Entities World. The caller drives Step at a fixed interval;
    /// this world is never registered in Unity's default PlayerLoop.
    /// Simulation currently runs on the main thread and does not claim Burst or Jobs acceleration.
    /// </summary>
    public sealed class SpaceCombatWorld : IDisposable
    {
        private static int worldSequence;
        private readonly World world;
        private readonly EntityManager manager;
        private readonly EntityQuery enemyQuery;
        private readonly EntityQuery bulletQuery;
        private readonly EntityArchetype enemyArchetype;
        private readonly EntityArchetype bulletArchetype;
        private readonly Entity[] enemyEntities;
        private readonly SpaceEnemyData[] enemySnapshots;
        private readonly SpaceEnemyData[] enemyStates;
        private readonly bool[] enemyAlive;
        private readonly SpaceSpatialGrid grid = new SpaceSpatialGrid();
        private readonly List<int> candidates;
        private readonly List<int> killValues;
        private readonly List<Entity> pendingRemoval;
        private readonly uint seed;
        private readonly int enemyCapacity;
        private readonly int bulletCapacity;
        private uint nextEnemySequence;
        private bool disposed;
        private float cullDistance = 100f;
        private int snapshotCount;
        private float largestRadius;
        private float largestMovement;

        public string WorldName { get; }
        public int LastNeighbourChecks { get; private set; }
        public int LastCollisionChecks { get; private set; }
        public int LastGridCellCount { get; private set; }

        public IReadOnlyList<int> KillValues
        {
            get
            {
                return killValues;
            }
        }

        public bool IsCreated
        {
            get
            {
                return !disposed && world.IsCreated;
            }
        }

        public int EnemyCount
        {
            get
            {
                return IsCreated ? enemyQuery.CalculateEntityCount() : 0;
            }
        }

        public int BulletCount
        {
            get
            {
                return IsCreated ? bulletQuery.CalculateEntityCount() : 0;
            }
        }

        public int LastCandidateChecks
        {
            get
            {
                return LastNeighbourChecks + LastCollisionChecks;
            }
        }

        public float CullDistance
        {
            get
            {
                return cullDistance;
            }
            set
            {
                ValidatePositive(value, nameof(CullDistance));
                cullDistance = value;
            }
        }

        public SpaceCombatWorld(int enemyCapacity = 1200, int bulletCapacity = 512, uint seed = 1)
        {
            if (enemyCapacity < 1 || bulletCapacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(enemyCapacity), "Combat capacities must be positive.");
            }
            this.enemyCapacity = enemyCapacity;
            this.bulletCapacity = bulletCapacity;
            this.seed = seed;
            enemyEntities = new Entity[enemyCapacity];
            enemySnapshots = new SpaceEnemyData[enemyCapacity];
            enemyStates = new SpaceEnemyData[enemyCapacity];
            enemyAlive = new bool[enemyCapacity];
            candidates = new List<int>(enemyCapacity);
            killValues = new List<int>(enemyCapacity);
            pendingRemoval = new List<Entity>(enemyCapacity + bulletCapacity);
            WorldName = "Space Incremental Combat " + Interlocked.Increment(ref worldSequence);
            world = new World(WorldName, WorldFlags.Game);
            manager = world.EntityManager;
            enemyArchetype = manager.CreateArchetype(typeof(SpaceEnemyData));
            bulletArchetype = manager.CreateArchetype(typeof(SpaceBulletData));
            enemyQuery = manager.CreateEntityQuery(ComponentType.ReadWrite<SpaceEnemyData>());
            bulletQuery = manager.CreateEntityQuery(ComponentType.ReadWrite<SpaceBulletData>());
            nextEnemySequence = 1;
        }

        public void Reset()
        {
            ThrowIfDisposed();
            manager.DestroyEntity(enemyQuery);
            manager.DestroyEntity(bulletQuery);
            grid.Clear();
            candidates.Clear();
            pendingRemoval.Clear();
            killValues.Clear();
            snapshotCount = 0;
            nextEnemySequence = 1;
            LastNeighbourChecks = 0;
            LastCollisionChecks = 0;
            LastGridCellCount = 0;
        }

        public Entity SpawnEnemy(Vector2 position, float health, float speed, float radius, int value, int kind = 0)
        {
            ThrowIfDisposed();
            ValidatePosition(position, nameof(position));
            ValidatePositive(health, nameof(health));
            ValidateNonNegative(speed, nameof(speed));
            ValidatePositive(radius, nameof(radius));
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            if (EnemyCount >= enemyCapacity)
            {
                return Entity.Null;
            }
            Entity entity = manager.CreateEntity(enemyArchetype);
            manager.SetComponentData(entity, new SpaceEnemyData
            {
                Position = ToFloat2(position),
                PreviousPosition = ToFloat2(position),
                Health = health,
                MaxHealth = health,
                Speed = speed,
                Radius = radius,
                Value = value,
                Kind = kind,
                Sequence = nextEnemySequence++
            });
            return entity;
        }

        public Entity SpawnBullet(Vector2 position, Vector2 direction, float speed, float damage, float radius = 0.12f, float lifetime = 2f)
        {
            ThrowIfDisposed();
            ValidatePosition(position, nameof(position));
            ValidatePosition(direction, nameof(direction));
            ValidatePositive(speed, nameof(speed));
            ValidatePositive(damage, nameof(damage));
            ValidateNonNegative(radius, nameof(radius));
            ValidatePositive(lifetime, nameof(lifetime));
            if (direction.sqrMagnitude < 0.000001f)
            {
                throw new ArgumentException("Bullet direction must be nonzero.", nameof(direction));
            }
            if (BulletCount >= bulletCapacity)
            {
                return Entity.Null;
            }
            Entity entity = manager.CreateEntity(bulletArchetype);
            manager.SetComponentData(entity, new SpaceBulletData
            {
                Position = ToFloat2(position),
                Direction = math.normalize(ToFloat2(direction)),
                Speed = speed,
                Damage = damage,
                Radius = radius,
                RemainingLifetime = lifetime
            });
            return entity;
        }

        public bool TryFindTarget(Vector2 origin, float range, out Vector2 target)
        {
            ThrowIfDisposed();
            ValidatePosition(origin, nameof(origin));
            ValidateNonNegative(range, nameof(range));
            LoadEnemies();
            BuildGrid(false);
            float2 from = ToFloat2(origin);
            grid.Collect(from - range, from + range, candidates);
            float bestDistance = range * range;
            uint bestSequence = uint.MaxValue;
            bool found = false;
            target = origin;
            foreach (int index in candidates)
            {
                SpaceEnemyData enemy = enemySnapshots[index];
                float distance = math.lengthsq(enemy.Position - from);
                if (distance <= bestDistance && (!found || distance < bestDistance || enemy.Sequence < bestSequence))
                {
                    bestDistance = distance;
                    bestSequence = enemy.Sequence;
                    target = ToVector2(enemy.Position);
                    found = true;
                }
            }
            return found;
        }

        public SpaceCombatResult Step(float dt, Vector2 playerPosition, float playerRadius = 0.55f)
        {
            ThrowIfDisposed();
            ValidateNonNegative(dt, nameof(dt));
            ValidatePosition(playerPosition, nameof(playerPosition));
            ValidateNonNegative(playerRadius, nameof(playerRadius));
            LastNeighbourChecks = 0;
            LastCollisionChecks = 0;
            killValues.Clear();
            SpaceCombatResult result = new SpaceCombatResult();
            if (dt == 0f)
            {
                return result;
            }

            pendingRemoval.Clear();
            LoadEnemies();
            float2 player = ToFloat2(playerPosition);
            float cullSquared = cullDistance * cullDistance;
            for (int i = 0; i < snapshotCount; i++)
            {
                if (math.lengthsq(enemySnapshots[i].Position - player) > cullSquared)
                {
                    RemoveEnemy(i);
                }
            }
            BuildGrid(false);
            MoveEnemies(dt, player, playerRadius, ref result);
            BuildGrid(true);
            LastGridCellCount = grid.CellCount;
            MoveBullets(dt, player, ref result);

            // All references and snapshots are finished before structural changes occur.
            for (int i = 0; i < snapshotCount; i++)
            {
                if (enemyAlive[i])
                {
                    manager.SetComponentData(enemyEntities[i], enemyStates[i]);
                }
            }
            foreach (Entity entity in pendingRemoval)
            {
                manager.DestroyEntity(entity);
            }
            pendingRemoval.Clear();
            return result;
        }

        public void CopyRenderData(List<SpaceRenderItem> enemies, List<SpaceRenderItem> bullets)
        {
            ThrowIfDisposed();
            if (enemies == null || bullets == null || ReferenceEquals(enemies, bullets))
            {
                throw new ArgumentException("Provide two distinct render lists.");
            }
            enemies.Clear();
            bullets.Clear();
            using (NativeArray<Entity> entities = enemyQuery.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity entity in entities)
                {
                    SpaceEnemyData data = manager.GetComponentData<SpaceEnemyData>(entity);
                    enemies.Add(new SpaceRenderItem
                    {
                        Position = ToVector2(data.Position),
                        Direction = ToVector2(math.normalizesafe(data.Position - data.PreviousPosition, new float2(0f, -1f))),
                        Radius = data.Radius,
                        HealthFraction = math.saturate(data.Health / data.MaxHealth),
                        Kind = data.Kind
                    });
                }
            }
            using (NativeArray<Entity> entities = bulletQuery.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity entity in entities)
                {
                    SpaceBulletData data = manager.GetComponentData<SpaceBulletData>(entity);
                    bullets.Add(new SpaceRenderItem
                    {
                        Position = ToVector2(data.Position),
                        Direction = ToVector2(data.Direction),
                        Radius = data.Radius,
                        HealthFraction = 1f,
                        Kind = 0
                    });
                }
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            // Unity may dispose World.All before a scene object's OnDestroy runs.
            // Query handles are invalid as soon as their owning world is released.
            if (world.IsCreated)
            {
                enemyQuery.Dispose();
                bulletQuery.Dispose();
                world.Dispose();
            }
            grid.Clear();
            candidates.Clear();
            pendingRemoval.Clear();
            killValues.Clear();
        }

        private void LoadEnemies()
        {
            largestRadius = 0f;
            largestMovement = 0f;
            using (NativeArray<Entity> entities = enemyQuery.ToEntityArray(Allocator.Temp))
            {
                snapshotCount = entities.Length;
                for (int i = 0; i < entities.Length; i++)
                {
                    SpaceEnemyData data = manager.GetComponentData<SpaceEnemyData>(entities[i]);
                    enemyEntities[i] = entities[i];
                    enemySnapshots[i] = data;
                    enemyStates[i] = data;
                    enemyAlive[i] = true;
                    largestRadius = math.max(largestRadius, data.Radius);
                }
            }
        }

        private void BuildGrid(bool moved)
        {
            grid.Clear();
            for (int i = 0; i < snapshotCount; i++)
            {
                if (enemyAlive[i])
                {
                    grid.Add(moved ? enemyStates[i].Position : enemySnapshots[i].Position, i);
                }
            }
        }

        private void MoveEnemies(float dt, float2 player, float playerRadius, ref SpaceCombatResult result)
        {
            for (int i = 0; i < snapshotCount; i++)
            {
                if (!enemyAlive[i])
                {
                    continue;
                }
                SpaceEnemyData source = enemySnapshots[i];
                float searchRadius = source.Radius + largestRadius + 0.08f;
                grid.Collect(source.Position - searchRadius, source.Position + searchRadius, candidates);
                float2 separation = float2.zero;
                int neighbours = 0;
                foreach (int otherIndex in candidates)
                {
                    if (otherIndex == i)
                    {
                        continue;
                    }
                    LastNeighbourChecks++;
                    SpaceEnemyData other = enemySnapshots[otherIndex];
                    float2 delta = source.Position - other.Position;
                    float distanceSquared = math.lengthsq(delta);
                    float preferredDistance = source.Radius + other.Radius + 0.08f;
                    if (distanceSquared >= preferredDistance * preferredDistance)
                    {
                        continue;
                    }
                    float distance = math.sqrt(distanceSquared);
                    float2 direction = distance > 0.00001f ? delta / distance : OverlapDirection(source.Sequence, other.Sequence);
                    separation += direction * (preferredDistance - distance);
                    neighbours++;
                }
                if (neighbours > 0)
                {
                    separation /= neighbours;
                    separation *= math.min(1f, dt * 12f);
                }
                SpaceEnemyData moved = source;
                moved.PreviousPosition = source.Position;
                moved.Position += math.normalizesafe(player - source.Position) * source.Speed * dt + separation;
                enemyStates[i] = moved;
                largestMovement = math.max(largestMovement, math.distance(moved.Position, source.Position));
            }

            // Contact and culling happen after all movement has read the same immutable snapshot.
            for (int i = 0; i < snapshotCount; i++)
            {
                if (!enemyAlive[i])
                {
                    continue;
                }
                SpaceEnemyData moved = enemyStates[i];
                if (math.lengthsq(moved.Position - player) > cullDistance * cullDistance)
                {
                    RemoveEnemy(i);
                    continue;
                }
                float contactRadius = moved.Radius + playerRadius;
                if (SegmentCircle(moved.PreviousPosition, moved.Position, player, contactRadius, out float fraction))
                {
                    result.PlayerDamage += 10f + math.max(0, moved.Kind) * 4f;
                    RemoveEnemy(i);
                }
            }
        }

        private void MoveBullets(float dt, float2 player, ref SpaceCombatResult result)
        {
            using (NativeArray<Entity> entities = bulletQuery.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity entity in entities)
                {
                    SpaceBulletData bullet = manager.GetComponentData<SpaceBulletData>(entity);
                    float step = math.min(dt, bullet.RemainingLifetime);
                    float2 start = bullet.Position;
                    float2 end = start + bullet.Direction * bullet.Speed * step;
                    float padding = bullet.Radius + largestRadius + largestMovement;
                    grid.Collect(math.min(start, end) - padding, math.max(start, end) + padding, candidates);
                    int closest = -1;
                    float closestFraction = float.PositiveInfinity;
                    uint closestSequence = uint.MaxValue;
                    foreach (int index in candidates)
                    {
                        if (!enemyAlive[index])
                        {
                            continue;
                        }
                        LastCollisionChecks++;
                        SpaceEnemyData enemy = enemyStates[index];
                        float2 enemyDisplacement = (enemy.Position - enemy.PreviousPosition) * (step / dt);
                        if (!SegmentCircle(start, end - enemyDisplacement, enemy.PreviousPosition, bullet.Radius + enemy.Radius, out float fraction))
                        {
                            continue;
                        }
                        if (fraction < closestFraction || (fraction == closestFraction && enemy.Sequence < closestSequence))
                        {
                            closest = index;
                            closestFraction = fraction;
                            closestSequence = enemy.Sequence;
                        }
                    }
                    if (closest >= 0)
                    {
                        SpaceEnemyData enemy = enemyStates[closest];
                        enemy.Health = math.max(0f, enemy.Health - bullet.Damage);
                        enemyStates[closest] = enemy;
                        if (enemy.Health <= 0f)
                        {
                            result.Kills++;
                            result.SalvageValue = (int)global::System.Math.Min(int.MaxValue, (long)result.SalvageValue + enemy.Value);
                            killValues.Add(enemy.Value);
                            RemoveEnemy(closest);
                        }
                        pendingRemoval.Add(entity);
                        continue;
                    }
                    bullet.Position = end;
                    bullet.RemainingLifetime -= step;
                    if (bullet.RemainingLifetime <= 0f || math.lengthsq(end - player) > cullDistance * cullDistance)
                    {
                        pendingRemoval.Add(entity);
                    }
                    else
                    {
                        manager.SetComponentData(entity, bullet);
                    }
                }
            }
        }

        private void RemoveEnemy(int index)
        {
            if (!enemyAlive[index])
            {
                return;
            }
            enemyAlive[index] = false;
            pendingRemoval.Add(enemyEntities[index]);
        }

        private float2 OverlapDirection(uint a, uint b)
        {
            uint lower = math.min(a, b);
            uint upper = math.max(a, b);
            uint hash = unchecked(lower * 73856093u ^ upper * 19349663u ^ seed * 83492791u);
            float angle = (hash & 65535u) * (math.PI * 2f / 65536f);
            float2 direction = new float2(math.cos(angle), math.sin(angle));
            return a < b ? direction : -direction;
        }

        private static bool SegmentCircle(float2 start, float2 end, float2 center, float radius, out float fraction)
        {
            float2 relative = start - center;
            float c = math.dot(relative, relative) - radius * radius;
            fraction = 0f;
            if (c <= 0f)
            {
                return true;
            }
            float2 delta = end - start;
            float a = math.dot(delta, delta);
            if (a < 0.0000001f)
            {
                return false;
            }
            float b = 2f * math.dot(relative, delta);
            float discriminant = b * b - 4f * a * c;
            if (discriminant < 0f)
            {
                return false;
            }
            fraction = (-b - math.sqrt(discriminant)) / (2f * a);
            return fraction >= 0f && fraction <= 1f;
        }

        private static float2 ToFloat2(Vector2 vector)
        {
            return new float2(vector.x, vector.y);
        }

        private static Vector2 ToVector2(float2 vector)
        {
            return new Vector2(vector.x, vector.y);
        }

        private static void ValidatePosition(Vector2 value, string name)
        {
            if (!float.IsFinite(value.x) || !float.IsFinite(value.y) || math.abs(value.x) > 1000000f || math.abs(value.y) > 1000000f)
            {
                throw new ArgumentOutOfRangeException(name, "Combat coordinates must be finite and within one million units.");
            }
        }

        private static void ValidatePositive(float value, string name)
        {
            if (!float.IsFinite(value) || value <= 0f)
            {
                throw new ArgumentOutOfRangeException(name);
            }
        }

        private static void ValidateNonNegative(float value, string name)
        {
            if (!float.IsFinite(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(name);
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed || !world.IsCreated)
            {
                throw new ObjectDisposedException(nameof(SpaceCombatWorld));
            }
        }
    }
}
