using UnityEngine;

namespace Peter28.System.FogOfWarSystem
{
    public static class FogDemoTerrain
    {
        public static float Height(float x, float z, bool elevated)
        {
            if (!elevated)
            {
                return 0f;
            }

            float ridge = 5.2f * Mathf.Exp(-Mathf.Pow((x - 2f) / 3.8f, 2f))
                * Mathf.Exp(-Mathf.Pow(z / 13f, 4f));
            float plateauDistance = Vector2.Distance(new Vector2(x, z), new Vector2(15f, 8f));
            float plateau = 3.4f * (1f - Mathf.SmoothStep(0f, 1f, (plateauDistance - 3f) / 5f));
            return Mathf.Max(ridge, plateau);
        }

        public static Mesh CreateMesh(bool elevated)
        {
            const int width = 96;
            const int depth = 80;
            Vector3[] vertices = new Vector3[(width + 1) * (depth + 1)];
            int[] triangles = new int[width * depth * 6];
            for (int z = 0; z <= depth; z++)
            {
                for (int x = 0; x <= width; x++)
                {
                    float worldX = -24f + x * 0.5f;
                    float worldZ = -20f + z * 0.5f;
                    vertices[x + z * (width + 1)] = new Vector3(worldX, Height(worldX, worldZ, elevated), worldZ);
                }
            }

            int cursor = 0;
            for (int z = 0; z < depth; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = x + z * (width + 1);
                    triangles[cursor++] = index;
                    triangles[cursor++] = index + width + 1;
                    triangles[cursor++] = index + 1;
                    triangles[cursor++] = index + 1;
                    triangles[cursor++] = index + width + 1;
                    triangles[cursor++] = index + width + 2;
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = elevated ? "Heightfield terrain" : "Flat terrain";
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
