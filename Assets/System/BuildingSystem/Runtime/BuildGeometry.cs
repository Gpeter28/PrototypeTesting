using UnityEngine;

namespace Peter28.System.BuildingSystem
{
    public static class BuildGeometry
    {
        public const float CellSize = 3f;

        public static Vector3 Size(BuildKind kind)
        {
            switch (kind)
            {
                case BuildKind.Floor:
                    return new Vector3(2.94f, 0.18f, 2.94f);
                case BuildKind.Wall:
                    return new Vector3(2.94f, 3f, 0.18f);
                case BuildKind.Pillar:
                    return new Vector3(0.48f, 3f, 0.48f);
                default:
                    return new Vector3(2.94f, 3f, 2.94f);
            }
        }

        public static Vector3 Center(BuildKind kind)
        {
            if (kind == BuildKind.Wall)
            {
                return new Vector3(0f, 1.5f, -1.5f);
            }
            return Vector3.up * Size(kind).y * 0.5f;
        }

        public static GameObject Create(BuildKind kind, Material body, Material trim, bool preview)
        {
            GameObject root = new GameObject(kind.ToString());
            if (kind == BuildKind.Ramp)
            {
                for (int i = 0; i < 10; i++)
                {
                    float height = (i + 1) * 0.3f;
                    Part(root.transform, "Step " + i, new Vector3(0f, height * 0.5f, -1.323f + i * 0.294f),
                        new Vector3(2.94f, height, 0.294f), body, preview);
                }
            }
            else
            {
                Part(root.transform, "Structure", Center(kind), Size(kind), body, preview);
            }
            if (!preview)
            {
                if (kind == BuildKind.Wall)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        Part(root.transform, "Wall rib", new Vector3(i * 1.35f, 1.5f, -1.5f),
                            new Vector3(0.09f, 3.04f, 0.25f), trim, true);
                    }
                    Part(root.transform, "Top rail", new Vector3(0f, 2.9f, -1.5f), new Vector3(3f, 0.12f, 0.26f), trim, true);
                }
                else if (kind == BuildKind.Floor)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        Part(root.transform, "Floor seam", new Vector3(i * 0.9f, 0.186f, 0f),
                            new Vector3(0.025f, 0.015f, 2.8f), trim, true);
                    }
                }
                else if (kind == BuildKind.Pillar)
                {
                    Part(root.transform, "Footing", new Vector3(0f, 0.12f, 0f), new Vector3(0.7f, 0.24f, 0.7f), trim, true);
                    Part(root.transform, "Capital", new Vector3(0f, 2.88f, 0f), new Vector3(0.7f, 0.24f, 0.7f), trim, true);
                }
            }
            return root;
        }

        public static GameObject Part(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool noCollider)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
            if (noCollider)
            {
                // Disabling immediately prevents a one-frame ghost collider before Destroy completes.
                Collider collider = part.GetComponent<Collider>();
                collider.enabled = false;
                if (Application.isPlaying)
                {
                    Object.Destroy(collider);
                }
                else
                {
                    Object.DestroyImmediate(collider);
                }
            }
            return part;
        }
    }
}
