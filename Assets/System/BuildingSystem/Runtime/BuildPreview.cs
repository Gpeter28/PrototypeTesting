using UnityEngine;

namespace Peter28.System.BuildingSystem
{
    public sealed class BuildPreview : MonoBehaviour
    {
        public Material Valid;
        public Material Invalid;
        public Material LineMaterial;
        private GameObject ghost;
        private BuildKind currentKind;
        private Renderer[] renderers;
        private LineRenderer ring;
        private LineRenderer[] edges;
        private bool initialized;

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Show(BuildKind kind, Vector3Int cell, int rotation, bool valid)
        {
            gameObject.SetActive(true);
            if (!initialized || kind != currentKind)
            {
                Rebuild(kind);
            }
            transform.SetPositionAndRotation((Vector3)cell * 3f + Vector3.up * 0.012f,
                Quaternion.Euler(0f, rotation * 90f, 0f));
            foreach (Renderer renderer in renderers)
            {
                renderer.sharedMaterial = valid ? Valid : Invalid;
            }
            Color color = valid ? new Color(0.12f, 1f, 0.85f) : new Color(1f, 0.22f, 0.22f);
            ring.startColor = color;
            ring.endColor = color;
            foreach (LineRenderer edge in edges)
            {
                edge.startColor = color;
                edge.endColor = color;
            }
        }

        private void Rebuild(BuildKind kind)
        {
            if (ghost != null)
            {
                Destroy(ghost);
            }
            currentKind = kind;
            initialized = true;
            ghost = BuildGeometry.Create(kind, Valid, Valid, true);
            ghost.name = "Ghost / 无碰撞预览";
            ghost.transform.SetParent(transform, false);
            renderers = ghost.GetComponentsInChildren<Renderer>();
            if (ring == null)
            {
                ring = MakeLine("Circular ground cursor", transform, 0.035f);
                ring.loop = true;
                ring.positionCount = 80;
                for (int i = 0; i < 80; i++)
                {
                    float angle = i * Mathf.PI * 2f / 80f;
                    ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * 2.18f, 0.035f, Mathf.Sin(angle) * 2.18f));
                }
            }
            edges = new LineRenderer[12];
            Vector3 size = BuildGeometry.Size(kind);
            Vector3 center = BuildGeometry.Center(kind);
            Vector3[] corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                corners[i] = center + Vector3.Scale(size * 0.5f,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
            }
            int index = 0;
            for (int i = 0; i < 8; i++)
            {
                for (int bit = 1; bit <= 4; bit *= 2)
                {
                    int other = i ^ bit;
                    if (other > i)
                    {
                        LineRenderer edge = MakeLine("Preview edge", ghost.transform, 0.024f);
                        edge.positionCount = 2;
                        edge.SetPosition(0, corners[i]);
                        edge.SetPosition(1, corners[other]);
                        edges[index] = edge;
                        index++;
                    }
                }
            }
        }

        private LineRenderer MakeLine(string name, Transform parent, float width)
        {
            GameObject lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.sharedMaterial = LineMaterial;
            line.useWorldSpace = false;
            line.widthMultiplier = width;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }
    }
}
