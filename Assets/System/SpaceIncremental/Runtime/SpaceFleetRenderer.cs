using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Peter28.System.SpaceIncremental
{
    public sealed class SpaceFleetRenderer : MonoBehaviour
    {
        public SpaceGame Game;
        public Mesh ShipMesh;
        public Mesh QuadMesh;
        public Mesh RingMesh;
        public Material PlayerMaterial;
        public Material[] EnemyMaterials;
        public Material BulletMaterial;
        public Material StarMaterial;
        public Material GridMaterial;
        public Material HealthMaterial;

        public int SubmittedInstances { get; private set; }
        public int SubmittedBatches { get; private set; }

        private readonly List<SpaceRenderItem> enemies = new List<SpaceRenderItem>(1600);
        private readonly List<SpaceRenderItem> bullets = new List<SpaceRenderItem>(1024);
        private readonly Matrix4x4[] matrices = new Matrix4x4[500];
        private readonly Matrix4x4[] stars = new Matrix4x4[300];
        private readonly Matrix4x4[] grid = new Matrix4x4[34];
        private int gridCount;

        private void Start()
        {
            global::System.Random random = new global::System.Random(1408);
            for (int i = 0; i < stars.Length; i++)
            {
                float x = (float)random.NextDouble() * 130f - 60f;
                float y = (float)random.NextDouble() * 80f - 40f;
                float size = 0.025f + (float)random.NextDouble() * 0.055f;
                stars[i] = Matrix4x4.TRS(new Vector3(x, y, 4f), Quaternion.identity,
                    new Vector3(size, size, 1f));
            }
            for (int i = -8; i <= 8; i++)
            {
                grid[gridCount++] = Matrix4x4.TRS(new Vector3(i * 4f, 0f, 3f), Quaternion.identity,
                    new Vector3(0.012f, 64f, 1f));
                grid[gridCount++] = Matrix4x4.TRS(new Vector3(0f, i * 4f, 3f), Quaternion.identity,
                    new Vector3(64f, 0.012f, 1f));
            }
        }

        private void LateUpdate()
        {
            if (Game == null || Game.Combat == null || Game.Session == null || ShipMesh == null)
            {
                return;
            }
            SubmittedInstances = 0;
            SubmittedBatches = 0;
            Draw(QuadMesh, StarMaterial, stars, stars.Length);
            Draw(QuadMesh, GridMaterial, grid, gridCount);
            matrices[0] = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * Game.Balance.ArenaHalfExtent);
            Draw(RingMesh, GridMaterial, matrices, 1);

            Game.Combat.CopyRenderData(enemies, bullets);
            for (int kind = 0; kind < EnemyMaterials.Length; kind++)
            {
                int count = 0;
                for (int i = 0; i < enemies.Count; i++)
                {
                    SpaceRenderItem item = enemies[i];
                    if (item.Kind != kind)
                    {
                        continue;
                    }
                    matrices[count++] = ShipMatrix(item.Position, item.Direction, item.Radius * 2.2f);
                    if (count == matrices.Length)
                    {
                        Draw(ShipMesh, EnemyMaterials[kind], matrices, count);
                        count = 0;
                    }
                }
                Draw(ShipMesh, EnemyMaterials[kind], matrices, count);
            }
            int bulletCount = 0;
            for (int i = 0; i < bullets.Count; i++)
            {
                SpaceRenderItem item = bullets[i];
                float angle = Mathf.Atan2(item.Direction.y, item.Direction.x) * Mathf.Rad2Deg - 90f;
                matrices[bulletCount++] = Matrix4x4.TRS(new Vector3(item.Position.x, item.Position.y, -0.3f),
                    Quaternion.Euler(0f, 0f, angle), new Vector3(0.12f, 0.65f, 1f));
                if (bulletCount == matrices.Length)
                {
                    Draw(QuadMesh, BulletMaterial, matrices, bulletCount);
                    bulletCount = 0;
                }
            }
            Draw(QuadMesh, BulletMaterial, matrices, bulletCount);
            int bars = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                SpaceRenderItem item = enemies[i];
                if (item.HealthFraction >= 0.999f)
                {
                    continue;
                }
                matrices[bars++] = Matrix4x4.TRS(new Vector3(item.Position.x, item.Position.y + item.Radius + 0.25f, -0.4f),
                    Quaternion.identity, new Vector3(item.HealthFraction * item.Radius * 2f, 0.055f, 1f));
                if (bars == matrices.Length)
                {
                    Draw(QuadMesh, HealthMaterial, matrices, bars);
                    bars = 0;
                }
            }
            Draw(QuadMesh, HealthMaterial, matrices, bars);
            matrices[0] = ShipMatrix(Game.PlayerPosition, Game.PlayerDirection, 1.3f);
            Draw(ShipMesh, PlayerMaterial, matrices, 1);
            int drones = Game.Session.DroneCount;
            for (int i = 0; i < drones; i++)
            {
                matrices[i] = ShipMatrix(Game.DronePosition(i), Game.PlayerDirection, 0.55f);
            }
            Draw(ShipMesh, BulletMaterial, matrices, drones);
        }

        private static Matrix4x4 ShipMatrix(Vector2 position, Vector2 direction, float size)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            return Matrix4x4.TRS(new Vector3(position.x, position.y, 0f), Quaternion.Euler(0f, 0f, angle),
                new Vector3(size, size, size));
        }

        private void Draw(Mesh mesh, Material material, Matrix4x4[] instances, int count)
        {
            if (count <= 0 || mesh == null || material == null)
            {
                return;
            }
            RenderParams parameters = new RenderParams(material);
            parameters.shadowCastingMode = ShadowCastingMode.Off;
            parameters.receiveShadows = false;
            Graphics.RenderMeshInstanced(parameters, mesh, 0, instances, count);
            SubmittedInstances += count;
            SubmittedBatches++;
        }
    }
}
