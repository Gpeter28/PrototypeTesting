using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingVfx : MonoBehaviour
    {
        public Material BubbleMaterial;
        public Material SparkMaterial;
        public Material RingMaterial;
        [Range(0f, 1f)] public float Intensity = 0.85f;
        public Color WaterColor = new Color(0.58f, 0.98f, 0.92f, 1f);
        public Color BiteColor = new Color(1f, 0.82f, 0.42f, 1f);
        private readonly global::System.Random random = new global::System.Random(4219);
        private readonly LineRenderer[] rings = new LineRenderer[12];
        private readonly Vector3[] origins = new Vector3[12];
        private readonly Vector3[] points = new Vector3[49];
        private readonly Color[] colors = new Color[12];
        private readonly float[] started = new float[12];
        private readonly float[] duration = new float[12];
        private readonly float[] radii = new float[12];
        private readonly float[] aspects = new float[12];
        private ParticleSystem bubbles;
        private ParticleSystem sparks;
        private int nextRing;

        private void Awake()
        {
            bubbles = CreateParticles("Bubble bursts", BubbleMaterial);
            sparks = CreateParticles("Catch sparkles", SparkMaterial);
            for (int i = 0; i < rings.Length; i++)
            {
                GameObject item = new GameObject("Ripple " + i, typeof(LineRenderer));
                item.transform.SetParent(transform, false);
                LineRenderer ring = item.GetComponent<LineRenderer>();
                ring.sharedMaterial = RingMaterial;
                ring.useWorldSpace = true;
                ring.loop = false;
                ring.positionCount = points.Length;
                ring.numCornerVertices = 2;
                ring.sortingOrder = 35;
                ring.enabled = false;
                rings[i] = ring;
            }
        }

        public void Contact(Vector3 position)
        {
            Burst(bubbles, position, WaterColor, 4, 0.7f, 0.15f, false);
            Ripple(position, WaterColor, 0.65f, 0.4f, 1f);
        }

        public void Nibble(Vector3 position, bool helper)
        {
            Burst(bubbles, position, WaterColor, helper ? 2 : 5, 0.9f, 0.14f, false);
            Burst(sparks, position, BiteColor, helper ? 2 : 4, 1.5f, 0.24f, false);
            Ripple(position, BiteColor, helper ? 0.4f : 0.65f, 0.35f, 1f);
        }

        public void Catch(Vector3 position, bool helper)
        {
            Burst(bubbles, position, WaterColor, helper ? 3 : 8, 1.6f, 0.17f, false);
            Burst(sparks, position, BiteColor, helper ? 4 : 9, 2.6f, 0.3f, false);
            Ripple(position, BiteColor, helper ? 0.65f : 1.05f, 0.5f, 1f);
        }

        public void ReplaceBait(Vector3 position)
        {
            Burst(bubbles, position, WaterColor, 12, 1.8f, 0.19f, false);
            Burst(sparks, position, BiteColor, 6, 1.2f, 0.23f, false);
            Ripple(position, WaterColor, 1.4f, 0.65f, 1f);
            Ripple(position, BiteColor, 0.95f, 0.5f, 1f, 0.12f);
        }

        public void Splash(Vector3 position)
        {
            Burst(bubbles, position, WaterColor, 9, 2f, 0.16f, true);
            Ripple(position, WaterColor, 1.1f, 0.6f, 0.28f);
        }

        public void Clear()
        {
            if (bubbles == null)
            {
                return;
            }
            bubbles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            sparks.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            for (int i = 0; i < rings.Length; i++)
            {
                duration[i] = 0f;
                rings[i].enabled = false;
            }
        }

        private void Update()
        {
            for (int i = 0; i < rings.Length; i++)
            {
                if (duration[i] <= 0f)
                {
                    continue;
                }
                float age = (Time.time - started[i]) / duration[i];
                if (age < 0f)
                {
                    continue;
                }
                if (age >= 1f)
                {
                    duration[i] = 0f;
                    rings[i].enabled = false;
                    continue;
                }
                float radius = Mathf.Lerp(0.12f, radii[i], 1f - (1f - age) * (1f - age));
                for (int point = 0; point < points.Length; point++)
                {
                    float angle = point * Mathf.PI * 2f / (points.Length - 1);
                    points[point] = origins[i] + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * aspects[i], 0f) * radius;
                }
                LineRenderer ring = rings[i];
                ring.SetPositions(points);
                ring.widthMultiplier = Mathf.Lerp(0.065f, 0.008f, age);
                Color color = colors[i];
                color.a *= (1f - age) * Intensity;
                ring.startColor = color;
                ring.endColor = color;
                ring.enabled = true;
            }
        }

        private void Ripple(Vector3 position, Color color, float radius, float lifetime, float aspect, float delay = 0f)
        {
            if (Intensity <= 0f)
            {
                return;
            }
            int index = nextRing;
            nextRing = (nextRing + 1) % rings.Length;
            rings[index].enabled = false;
            origins[index] = position;
            colors[index] = color;
            radii[index] = radius;
            duration[index] = lifetime;
            aspects[index] = aspect;
            started[index] = Time.time + delay;
        }

        private void Burst(ParticleSystem system, Vector3 position, Color color, int count, float speed, float size, bool splash)
        {
            if (Intensity <= 0f)
            {
                return;
            }
            system.Play(false);
            int amount = Mathf.CeilToInt(count * Intensity);
            for (int i = 0; i < amount; i++)
            {
                float angle = (i + (float)random.NextDouble() * 0.7f) * Mathf.PI * 2f / amount;
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                if (splash)
                {
                    direction.y = Mathf.Abs(direction.y) + 0.3f;
                }
                ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
                {
                    position = position + direction * 0.12f,
                    velocity = direction * speed * Range(0.6f, 1f) + Vector3.up * 0.35f,
                    startLifetime = Range(0.4f, 0.72f),
                    startSize = size * Range(0.75f, 1.3f),
                    startColor = new Color(color.r, color.g, color.b, Intensity),
                    rotation = Range(0f, 360f)
                };
                system.Emit(emit, 1);
            }
        }

        private float Range(float minimum, float maximum)
        {
            return Mathf.Lerp(minimum, maximum, (float)random.NextDouble());
        }

        private ParticleSystem CreateParticles(string title, Material material)
        {
            GameObject item = new GameObject(title, typeof(ParticleSystem));
            item.transform.SetParent(transform, false);
            ParticleSystem system = item.GetComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1f;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.maxParticles = 128;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.15f, 1f), new Keyframe(0.65f, 0.8f), new Keyframe(1f, 0f)));
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            }, new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.85f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            });
            fade.color = gradient;
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingOrder = 36;
            renderer.maxParticleSize = 0.08f;
            return system;
        }
    }
}
