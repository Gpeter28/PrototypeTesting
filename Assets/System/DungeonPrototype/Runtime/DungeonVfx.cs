using UnityEngine;

namespace Peter28.System.DungeonPrototype
{
    internal sealed class DungeonVfx : MonoBehaviour
    {
        public static readonly Color Ice = new Color(0.26f, 0.88f, 1f);
        public static readonly Color Brass = new Color(1f, 0.72f, 0.31f);
        public static readonly Color Danger = new Color(1f, 0.25f, 0.29f);

        private const int Points = 40;
        private const int Capacity = 100;
        private readonly LineRenderer[] lines = new LineRenderer[Capacity];
        private readonly float[] created = new float[Capacity];
        private readonly float[] expires = new float[Capacity];
        private readonly Color[] colors = new Color[Capacity];
        private readonly float[] widths = new float[Capacity];
        private readonly float[] growth = new float[Capacity];
        private readonly Transform[] followers = new Transform[Capacity];
        private Material material;
        private int next;

        private void Awake()
        {
            material = new Material(Shader.Find("Sprites/Default"));
            for (int i = 0; i < lines.Length; i++)
            {
                var child = new GameObject("Combat FX stroke");
                child.transform.SetParent(transform, false);
                LineRenderer line = child.AddComponent<LineRenderer>();
                line.sharedMaterial = material;
                line.useWorldSpace = false;
                line.numCapVertices = 2;
                line.alignment = LineAlignment.TransformZ;
                line.enabled = false;
                lines[i] = line;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i].enabled = false;
                followers[i] = null;
            }
        }

        public void Arc(Vector3 at, float radius, float angle, float sweep, Color color, float width,
            float duration, float expand = 1f, Transform follow = null)
        {
            LineRenderer line = Begin(at, color, width, duration, Quaternion.Euler(90f, 0f, 0f), expand, follow);
            line.positionCount = Points;
            for (int i = 0; i < Points; i++)
            {
                float radians = (angle - sweep / 2f + sweep * i / (Points - 1)) * Mathf.Deg2Rad;
                line.SetPosition(i, new Vector3(Mathf.Sin(radians) * radius, Mathf.Cos(radians) * radius, 0f));
            }
        }

        public void Trail(Vector3 from, Vector3 to, Color color, float width, float duration)
        {
            if ((from - to).sqrMagnitude < 0.002f)
            {
                return;
            }
            LineRenderer line = Begin(from, color, width, duration, Quaternion.Euler(90f, 0f, 0f), 1f, null);
            line.positionCount = 2;
            line.SetPosition(0, Vector3.zero);
            line.SetPosition(1, line.transform.InverseTransformPoint(to));
            line.endWidth = width * 0.25f;
        }

        public void Burst(Vector3 center, Color color, float radius, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * (Mathf.PI * 2f / count);
                Vector3 vector = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Trail(center + vector * radius * 0.36f, center + vector * radius, color, 0.08f, 0.22f);
            }
        }

        private LineRenderer Begin(Vector3 at, Color color, float width, float duration, Quaternion rotation,
            float expand, Transform follow)
        {
            int index = next;
            next = (next + 1) % lines.Length;
            LineRenderer line = lines[index];
            line.transform.SetPositionAndRotation(at, rotation);
            line.transform.localScale = Vector3.one;
            line.startColor = color;
            line.endColor = color;
            line.startWidth = width;
            line.endWidth = width;
            line.enabled = true;
            created[index] = Time.time;
            expires[index] = Time.time + duration;
            colors[index] = color;
            widths[index] = width;
            growth[index] = expand;
            followers[index] = follow;
            return line;
        }

        private void LateUpdate()
        {
            float now = Time.time;
            for (int i = 0; i < lines.Length; i++)
            {
                LineRenderer line = lines[i];
                if (!line.enabled)
                {
                    continue;
                }
                if (now >= expires[i])
                {
                    line.enabled = false;
                    followers[i] = null;
                    continue;
                }
                if (followers[i] != null)
                {
                    line.transform.position = followers[i].position + Vector3.up * 0.14f;
                }
                float elapsed = Mathf.InverseLerp(created[i], expires[i], now);
                Color fade = colors[i];
                fade.a *= 1f - elapsed * elapsed;
                line.startColor = fade;
                line.endColor = fade;
                line.startWidth = widths[i] * (1f - elapsed * 0.7f);
                line.transform.localScale = Vector3.one * Mathf.Lerp(1f, growth[i], elapsed);
            }
        }

        private void OnDestroy()
        {
            Destroy(material);
        }
    }
}
