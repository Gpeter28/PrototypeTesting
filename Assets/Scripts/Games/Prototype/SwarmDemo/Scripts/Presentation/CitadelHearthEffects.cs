using System.Collections.Generic;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class CitadelHearthEffects : MonoBehaviour
    {
        private const int SparksPerFire = 3;
        private const int PuffsPerChimney = 6;
        private readonly Sprite[] fireFrames = new Sprite[4];
        private SpriteRenderer[] flames;
        private SpriteRenderer[] halos;
        private SpriteRenderer[] sparks;
        private SpriteRenderer[] puffs;
        private bool interior;

        public void Initialize(SpriteRenderer map, bool interior)
        {
            if (flames != null)
            {
                return;
            }

            var marks = new Dictionary<string, Sprite>();
            foreach (var sprite in Resources.LoadAll<Sprite>("StoneOath/HearthMarks"))
            {
                marks.Add(sprite.name, sprite);
            }
            if (marks.Count != 8)
            {
                Debug.LogWarning("Stonewatch hearth artwork is incomplete.", this);
                return;
            }

            this.interior = interior;
            for (int i = 0; i < fireFrames.Length; i++)
            {
                fireFrames[i] = marks["Flame" + i];
            }

            int fireCount = interior ? 1 : 2;
            flames = new SpriteRenderer[fireCount];
            halos = new SpriteRenderer[fireCount];
            sparks = new SpriteRenderer[fireCount * SparksPerFire];
            puffs = new SpriteRenderer[interior ? PuffsPerChimney * 2 : 0];
            for (int i = 0; i < flames.Length; i++)
            {
                Vector2 source = interior ? new Vector2(1300f, 762f)
                    : i == 0 ? new Vector2(117f, 495f) : new Vector2(202f, 466f);
                var fire = Anchor(map, interior ? "Smithy coals" : "Gate brazier " + (i + 1), source);
                if (!interior)
                {
                    fire.localScale *= .60f;
                }
                halos[i] = Mark(map, fire, "Reflected firelight", marks["Glow"], 2);
                flames[i] = Mark(map, fire, "Flame", fireFrames[0], 4);
                for (int j = 0; j < SparksPerFire; j++)
                {
                    sparks[i * SparksPerFire + j] = Mark(map, fire, "Rising ember", marks["Ember"], 5);
                }
            }

            if (interior)
            {
                var forge = Anchor(map, "Smithy chimney", new Vector2(1278f, 517f));
                var watch = Anchor(map, "Guardhouse chimney", new Vector2(1576f, 169f));
                for (int i = 0; i < puffs.Length; i++)
                {
                    var chimney = i < PuffsPerChimney ? forge : watch;
                    puffs[i] = Mark(map, chimney, "Woodsmoke", marks[i % 2 == 0 ? "Smoke0" : "Smoke1"], 3);
                }
            }
            SetTime(0f);
        }

        // An anchor's local coordinates are pixels in the original painted map.
        private static Transform Anchor(SpriteRenderer map, string label, Vector2 pixel)
        {
            var anchor = new GameObject(label).transform;
            anchor.SetParent(map.transform, false);
            Bounds bounds = map.sprite.bounds;
            Vector2 unit = new Vector2(bounds.size.x / 1672f, bounds.size.y / 941f);
            anchor.localPosition = new Vector3(bounds.min.x + pixel.x * unit.x, bounds.max.y - pixel.y * unit.y, 0f);
            anchor.localScale = new Vector3(unit.x, unit.y, 1f);
            return anchor;
        }

        private static SpriteRenderer Mark(SpriteRenderer map, Transform parent, string label, Sprite sprite, int order)
        {
            var leaf = new GameObject(label);
            leaf.transform.SetParent(parent, false);
            var renderer = leaf.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerID = map.sortingLayerID;
            renderer.sortingOrder = map.sortingOrder + order;
            return renderer;
        }

        public void SetTime(float seconds)
        {
            if (flames == null)
            {
                return;
            }
            for (int i = 0; i < flames.Length; i++)
            {
                DrawFire(i, seconds + i * 2.73f);
            }
            for (int i = 0; i < puffs.Length; i++)
            {
                DrawSmoke(i, seconds);
            }
        }

        private void DrawFire(int index, float time)
        {
            float flicker = .53f * Mathf.Sin(time * 8.4f) + .29f * Mathf.Sin(time * 13.7f + 1.4f)
                + .18f * Mathf.Sin(time * 18.1f);
            float width = interior ? 53f : 23f;
            float height = (interior ? 20f : 27f) * (1f + .17f * flicker);
            float lean = Mathf.Sin(time * 4.17f + .8f) * 2.4f;
            var flame = flames[index];
            flame.sprite = fireFrames[Mathf.FloorToInt(Mathf.Repeat(time * 7.5f, fireFrames.Length))];
            flame.transform.localPosition = new Vector3(lean * .35f, height * .47f, 0f);
            flame.transform.localScale = new Vector3(width * (1f - .09f * flicker), height, 1f);
            flame.transform.localRotation = Quaternion.Euler(0f, 0f, -lean);
            flame.color = interior ? new Color(1f, .88f, .74f, .85f) : new Color(1f, .96f, .84f, .97f);

            var halo = halos[index];
            float spread = (interior ? 78f : 67f) * (1f + .06f * flicker);
            halo.transform.localPosition = new Vector3(0f, interior ? 7f : 11f, 0f);
            halo.transform.localScale = new Vector3(spread, spread * (interior ? .65f : .87f), 1f);
            halo.color = new Color(1f, 1f, 1f, .42f + .17f * flicker);

            for (int j = 0; j < SparksPerFire; j++)
            {
                float age = Mathf.Repeat(time / 1.95f + j / (float)SparksPerFire, 1f);
                float sideways = age * (7f + j * 1.8f) + Mathf.Sin(age * 5.8f + j * 2f) * age * 3.5f;
                var spark = sparks[index * SparksPerFire + j];
                spark.transform.localPosition = new Vector3(sideways, height * .45f + age * (interior ? 15f : 32f), 0f);
                spark.transform.localScale = new Vector3(3.6f - age, 3.8f - age * 2f, 1f);
                float brightness = Mathf.Sin(Mathf.PI * age);
                spark.color = new Color(1f, 1f, 1f, brightness * .83f);
            }
        }

        private void DrawSmoke(int index, float time)
        {
            bool forge = index < PuffsPerChimney;
            int step = index % PuffsPerChimney;
            float age = Mathf.Repeat(time / (forge ? 4.1f : 3.6f) + step / (float)PuffsPerChimney, 1f);
            float current = Mathf.Sin(time * 1.2f + step * .35f);
            float drift = age * age * (forge ? 34f : 23f) + age * current * 4f;
            var puff = puffs[index];
            puff.transform.localPosition = new Vector3(drift, 2f + age * (forge ? 69f : 44f), 0f);
            float width = (forge ? 1f : .77f) * Mathf.Lerp(14f, 53f, age);
            puff.transform.localScale = new Vector3(width, width * 1.2f, 1f);
            puff.transform.localRotation = Quaternion.Euler(0f, 0f, -9f - age * (16f + 8f * current));
            float opacity = Mathf.SmoothStep(0f, 1f, age * 9f) * (1f - Mathf.InverseLerp(.20f, 1f, age));
            var tint = Color.Lerp(new Color(.62f, .68f, .72f), Color.white, age);
            tint.a = opacity * (forge ? .91f : .70f);
            puff.color = tint;
        }
    }
}
