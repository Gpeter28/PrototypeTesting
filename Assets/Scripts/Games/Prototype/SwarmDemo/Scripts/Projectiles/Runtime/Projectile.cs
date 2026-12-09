using System.Collections.Generic;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    // 本体只组织生命周期：轨迹 -> 碰撞 -> 命中结算 -> 表现 -> 回收。
    public sealed class Projectile : MonoBehaviour
    {
        readonly List<ProjectileContact> contacts = new List<ProjectileContact>();
        DemoGame game;
        ProjectilePool pool;
        HitResolver hits;
        [SerializeField] private ProjectileView view;
        private bool viewInitialized;
        public ProjectileContext Context { get; private set; }
        public ProjectileState State { get; } = new ProjectileState();
        public bool IsSpawned { get; private set; }
        public ProjectileReleaseReason? LastReleaseReason { get; private set; }

        internal void Initialize(DemoGame game, ProjectilePool pool, HitResolver hits)
        {
            this.game = game;
            this.pool = pool;
            this.hits = hits;
            if (viewInitialized)
            {
                return;
            }

            view.Initialize(game);
            viewInitialized = true;
        }

        internal void Launch(SpawnRequest request)
        {
            Context = request.Context;
            State.Reset(request);
            contacts.Clear();
            LastReleaseReason = null;
            transform.position = State.Position;
            view.OnSpawn(Context);
            view.OnPositionChanged(State.Direction);
            IsSpawned = true;
            gameObject.SetActive(true);
        }

        void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (!IsSpawned || !game.Running || deltaTime <= 0)
            {
                return;
            }

            // 对弯曲轨迹细分路径；碰撞与累计距离使用同一段，避免大帧跳跃。
            while (deltaTime > 0 && IsSpawned)
            {
                if (State.Age >= Context.Lifetime)
                {
                    Release(ProjectileReleaseReason.LifetimeExpired);
                    break;
                }

                if (State.Distance >= Context.MaxDistance)
                {
                    Release(ProjectileReleaseReason.DistanceReached);
                    break;
                }

                float dt = Mathf.Min(deltaTime, Mathf.Min(1f / 120, Context.Lifetime - State.Age));
                Advance(dt);
                deltaTime -= dt;
            }
        }

        void Advance(float dt)
        {
            Vector2 start = State.Position;
            Vector2 end = Context.Trajectory.NextPosition(Context, State, dt);
            float distance = Vector2.Distance(start, end);
            float remaining = Context.MaxDistance - State.Distance;
            bool reachedDistance = distance >= remaining;
            if (reachedDistance && distance > 0)
            {
                dt *= remaining / distance;
                end = Vector2.MoveTowards(start, end, remaining);
                distance = remaining;
            }

            if (distance > .000001f)
            {
                State.Direction = (end - start).normalized;
            }

            ProjectileCollision.Collect(start, end, game.Enemies, Context, State, contacts);
            foreach (var contact in contacts)
            {
                if (!contact.Target || !contact.Target.Alive)
                {
                    continue;
                }

                var hit = new HitContext(contact.Target, Vector2.Lerp(start, end, contact.Fraction), State.Direction, Context);
                bool exhausted = hits.Resolve(hit, State, out var damage);
                if (damage.AppliedDamage > 0f)
                {
                    view.OnImpact(hit);
                }
                if (!exhausted)
                {
                    continue;
                }

                Move(hit.Position, distance * contact.Fraction, dt * contact.Fraction);
                Release(ProjectileReleaseReason.HitExhausted);
                return;
            }

            Move(end, distance, dt);
            if (reachedDistance)
            {
                Release(ProjectileReleaseReason.DistanceReached);
            }
            else if (State.Age >= Context.Lifetime)
            {
                Release(ProjectileReleaseReason.LifetimeExpired);
            }
        }

        void Move(Vector2 position, float distance, float dt)
        {
            State.Position = position;
            State.Distance += distance;
            State.Age += dt;
            transform.position = position;
            view.OnPositionChanged(State.Direction);
        }

        public void Release(ProjectileReleaseReason reason)
        {
            if (!IsSpawned)
            {
                return;
            }

            IsSpawned = false;
            LastReleaseReason = reason;
            hits.Expire(Context, State, reason);
            view.OnRelease(reason);
            pool.Return(this);
        }
    }
}
