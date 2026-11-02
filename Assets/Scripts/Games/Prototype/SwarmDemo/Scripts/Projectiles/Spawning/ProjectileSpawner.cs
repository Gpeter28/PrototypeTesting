using System;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class ProjectileSpawner
    {
        readonly DemoGame game;
        readonly ProjectilePool pool;
        readonly HitResolver hits;

        public ProjectileSpawner(DemoGame game, ProjectilePool pool)
        {
            this.game = game;
            this.pool = pool;
            hits = new HitResolver(new IProjectileEffect[]
            {
                new SplitOnHit(this),
                new FollowUpOnHit(game, this),
                new ExplosionOnHit(game)
            });
        }

        public Projectile Spawn(SpawnRequest request)
        {
            if (request.Context.Trajectory == null)
            {
                throw new ArgumentException("SpawnRequest must contain a trajectory snapshot.");
            }
            var projectile = pool.Rent();
            if (!projectile)
            {
                return null;
            }
            projectile.Initialize(game, pool, hits);
            projectile.Launch(request);
            return projectile;
        }
    }
}
