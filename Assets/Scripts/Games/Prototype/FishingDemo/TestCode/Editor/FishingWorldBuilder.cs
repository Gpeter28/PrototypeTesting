using global::System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class FishingWorldBuilder
    {
        public static FishingWorldView Build(Camera camera)
        {
            GameObject root = new GameObject("Tidewater · 2D World");
            FishingWorldView world = root.AddComponent<FishingWorldView>();
            world.WorldCamera = camera;
            Transform background = Group(root.transform, "01 · Sky and water");
            Rect(background, "Warm sky", 0f, 7.2f, 90f, 3.6f, "F3D9AD", -100);
            Circle(background, "Sun halo", 10.5f, 7.5f, 2.6f, 2.6f, "F7E3B9", -99);
            Circle(background, "Evening sun", 10.5f, 7.5f, 1.65f, 1.65f, "FFF0C3", -98);
            for (int i = 0; i < 5; i++)
            {
                float x = -15f + i * 8.2f;
                Circle(background, "Cloud", x, 8.4f - i % 2 * 0.5f, 3.4f, 0.23f, "FBE8C7", -97);
            }
            Mountain(background, "DistantIslandA", 4f, 5.4f, 8f, 1.7f, "91B7AB", -96);
            Mountain(background, "DistantIslandB", 12.7f, 5.4f, 6.5f, 1.1f, "76A69C", -95);
            Mountain(background, "DistantIslandC", -5f, 5.4f, 7f, 1f, "A5BCAF", -96);
            FishingArtBuilder.Shape(background, "Water · 80 percent", FishingArtBuilder.Water, new Vector2(0f, -1.8f), new Vector2(90f, 14.4f), Color.white, -90);
            for (int i = 0; i < 5; i++)
            {
                float x = -12f + i * 6f;
                FishingArtBuilder.Polygon(background, "LightShaft" + i, new Vector2[]
                {
                    new Vector2(x, 5.35f),
                    new Vector2(x + 0.5f, 5.35f),
                    new Vector2(x - 3f, -6f),
                    new Vector2(x - 5f, -6f)
                }, new Color(0.6f, 0.95f, 0.8f, 0.045f), -85);
            }
            Transform shore = Group(root.transform, "02 · Shore and angler");
            BuildShore(shore);
            Transform[] waves = new Transform[18];
            for (int i = 0; i < waves.Length; i++)
            {
                waves[i] = Rect(shore, "Surface shimmer", -17f + i * 2f, 5.4f, 1.1f + i % 3 * 0.3f, 0.045f, "B5E5CF", 6).transform;
            }
            world.Wavelets = waves;
            Transform seabed = Group(root.transform, "03 · Seabed garden");
            BuildSeabed(seabed, world);
            Transform bubbles = Group(root.transform, "04 · Drifting bubbles");
            world.Bubbles = new Transform[30];
            for (int i = 0; i < world.Bubbles.Length; i++)
            {
                float x = Mathf.Sin(i * 7.23f) * 15.8f;
                float y = -7f + i % 13;
                float size = 0.025f + i % 4 * 0.016f;
                SpriteRenderer bubble = Circle(bubbles, "Bubble", x, y, size, size, "9CD9CB", -20);
                bubble.color = new Color(0.65f, 0.88f, 0.8f, 0.35f);
                world.Bubbles[i] = bubble.transform;
            }
            world.FishRoot = Group(root.transform, "05 · Living fish");
            world.PlayerHook = Hook(root.transform, "Player hook", new Vector3(-5.3f, 7.2f, 0f), false);
            world.HelperHooks = new FishingHookView[3];
            for (int i = 0; i < world.HelperHooks.Length; i++)
            {
                world.HelperHooks[i] = Hook(root.transform, "Automatic angler " + (i + 1), new Vector3(-2f + i * 5f, 5.45f, 0f), true);
            }
            world.FishPrefab = CreateFishPrefab();
            return world;
        }

        private static void BuildShore(Transform parent)
        {
            Mountain(parent, "ShoreRock", -16f, 5.35f, 7.5f, 1.5f, "3F766D", -5);
            Circle(parent, "Grass bank", -15.1f, 5.85f, 5f, 1.1f, "577C63", 0);
            Rect(parent, "Fishing hut", -13.1f, 6.55f, 1.95f, 1.7f, "C48B60", 1);
            Rect(parent, "Hut door", -12.85f, 6.25f, 0.52f, 1.05f, "466860", 2);
            Rect(parent, "Hut window", -13.65f, 6.7f, 0.48f, 0.5f, "F5D78E", 2);
            Mountain(parent, "HutRoof", -13.1f, 7.3f, 2.65f, 0.8f, "46685F", 3);
            Rect(parent, "Chimney", -13.85f, 7.72f, 0.27f, 0.67f, "46685F", 2);
            for (int i = 0; i < 4; i++)
            {
                float x = -16.5f + i * 0.85f;
                Rect(parent, "Tree trunk", x, 6.7f, 0.15f, 2.2f, "395A52", 0);
                Circle(parent, "Tree canopy", x, 7.9f + i % 2 * 0.23f, 1.6f, 1.3f, "4F7E66", 1);
            }
            Rect(parent, "Pier shadow", -9.35f, 5.52f, 7.1f, 0.26f, "315C58", 4);
            Rect(parent, "Wooden pier", -9.35f, 5.7f, 7.1f, 0.23f, "CBA576", 6);
            for (int i = 0; i < 14; i++)
            {
                Rect(parent, "Plank seam", -12.7f + i * 0.5f, 5.76f, 0.025f, 0.1f, "8F7354", 7);
            }
            for (int i = 0; i < 4; i++)
            {
                Rect(parent, "Pier piling", -12.2f + i * 1.9f, 5.1f, 0.18f, 1.35f, "77694F", 5);
            }
            Rect(parent, "Bait crate", -9.7f, 6.02f, 0.7f, 0.55f, "AD7952", 8);
            Rect(parent, "Crate stripe", -9.7f, 6.06f, 0.74f, 0.08f, "DFB879", 9);
            Circle(parent, "Boot left", -7.2f, 5.9f, 0.37f, 0.19f, "244D52", 12);
            Circle(parent, "Boot right", -6.72f, 5.9f, 0.37f, 0.19f, "244D52", 12);
            Rect(parent, "Trousers", -6.98f, 6.13f, 0.49f, 0.45f, "365F61", 10);
            Circle(parent, "Yellow raincoat", -7.02f, 6.51f, 0.79f, 0.9f, "EDB958", 11);
            Circle(parent, "Face", -6.92f, 7.08f, 0.53f, 0.53f, "F7D6A1", 12);
            Circle(parent, "Hat crown", -6.99f, 7.36f, 0.76f, 0.33f, "365F61", 13);
            Circle(parent, "Hat brim", -6.84f, 7.25f, 1.05f, 0.13f, "284D51", 14);
            Circle(parent, "Eye", -6.73f, 7.11f, 0.045f, 0.06f, "24474B", 14);
            Circle(parent, "Hand", -6.55f, 6.59f, 0.24f, 0.22f, "F7D6A1", 15);
            FishingArtBuilder.Line(parent, "Fishing rod", new Vector3[]
            {
                new Vector3(-6.7f, 6.38f, 0f),
                new Vector3(-5.8f, 7.18f, 0f),
                new Vector3(-5.3f, 7.2f, 0f)
            }, FishingArtBuilder.ColorOf("284D51"), 0.055f, 16);
            for (int i = 0; i < 3; i++)
            {
                float x = 1.5f + i * 4f;
                FishingArtBuilder.Line(parent, "Distant gull", new Vector3[]
                {
                    new Vector3(x - 0.16f, 7.8f - i * 0.25f, 0f),
                    new Vector3(x, 7.74f - i * 0.25f, 0f),
                    new Vector3(x + 0.16f, 7.8f - i * 0.25f, 0f)
                }, FishingArtBuilder.ColorOf("769589"), 0.025f, -93);
            }
        }

        private static void BuildSeabed(Transform parent, FishingWorldView world)
        {
            Circle(parent, "Far left reef", -15f, -6.5f, 13f, 6f, "164D59", -65);
            Circle(parent, "Far right reef", 15f, -6f, 12f, 6.6f, "164D59", -65);
            Circle(parent, "Sand dune left", -9f, -9.4f, 21f, 3.9f, "326268", -15);
            Circle(parent, "Sand dune right", 10f, -9.4f, 22f, 3.5f, "2E5B62", -15);
            List<Transform> kelp = new List<Transform>();
            for (int i = 0; i < 18; i++)
            {
                float x = -16f + i * 1.85f;
                float height = i < 4 || i > 13 ? 2.4f + i % 4 * 0.5f : 0.5f + i % 3 * 0.2f;
                Transform plant = Group(parent, "Swaying kelp");
                plant.localPosition = new Vector3(x, -8.1f, 0f);
                Rect(plant, "Stem", 0f, height / 2f, 0.04f, height, "438C83", -11);
                for (int j = 0; j < 6; j++)
                {
                    float direction = j % 2 == 0 ? -1f : 1f;
                    SpriteRenderer leaf = Circle(plant, "Leaf", direction * 0.16f, height * (0.2f + j * 0.13f), 0.38f, height * 0.36f, i % 2 == 0 ? "397F78" : "4C9586", -10);
                    leaf.transform.localRotation = Quaternion.Euler(0f, 0f, direction * -32f);
                }
                kelp.Add(plant);
            }
            world.Kelp = kelp.ToArray();
            for (int i = 0; i < 12; i++)
            {
                float x = -15.5f + i * 2.7f;
                float size = 0.6f + i % 3 * 0.25f;
                Circle(parent, "Pebble", x, -7.6f - i % 2 * 0.15f, size * 1.8f, size * 0.7f, "477079", -5);
                Circle(parent, "Pebble light", x - size * 0.2f, -7.47f - i % 2 * 0.15f, size, size * 0.18f, "608A88", -4);
            }
            for (int i = 0; i < 7; i++)
            {
                float x = i < 4 ? -14f + i * 0.7f : 11f + i * 0.5f;
                float h = 0.8f + i % 3 * 0.25f;
                string coral = i < 4 ? "C98475" : "C4AB7C";
                Rect(parent, "Coral trunk", x, -7.6f + h / 2f, 0.12f, h, coral, 3);
                Circle(parent, "Coral tip", x, -7.6f + h, 0.2f, 0.28f, coral, 3);
                Circle(parent, "Coral branch", x + 0.15f, -7.4f + h * 0.55f, 0.4f, 0.14f, coral, 3);
            }
        }

        private static FishingHookView Hook(Transform parent, string name, Vector3 rodTip, bool helper)
        {
            Transform root = Group(parent, name);
            FishingHookView hook = root.gameObject.AddComponent<FishingHookView>();
            hook.RodTip = rodTip;
            hook.Lure = Group(root, "Lure");
            Circle(hook.Lure, "Lure glow", 0f, 0f, 0.62f, 0.62f, helper ? "65ACA7" : "7BBEAA", 23).color = new Color(1f, 0.85f, 0.5f, 0.16f);
            Circle(hook.Lure, "Bait", 0f, 0f, 0.17f, 0.25f, helper ? "B5E5D0" : "FFD784", 26);
            LineRenderer metal = FishingArtBuilder.Line(hook.Lure, "Curved hook", new Vector3[]
            {
                new Vector3(0f, 0.27f, 0f),
                new Vector3(0f, -0.19f, 0f),
                new Vector3(0.08f, -0.28f, 0f),
                new Vector3(0.18f, -0.23f, 0f),
                new Vector3(0.19f, -0.09f, 0f)
            }, FishingArtBuilder.ColorOf("F9E8BB"), 0.045f, 27);
            metal.useWorldSpace = false;
            hook.FishingLine = FishingArtBuilder.Line(parent, name + " line", new Vector3[]
            {
                rodTip,
                Vector3.zero
            }, new Color(0.85f, 0.95f, 0.85f, helper ? 0.25f : 0.7f), helper ? 0.014f : 0.022f, 22);
            hook.RadiusRing = FishingArtBuilder.Line(parent, name + " radius", new Vector3[]
            {
                Vector3.zero,
                Vector3.one
            }, Color.white, helper ? 0.018f : 0.025f, 20);
            hook.Refresh(1.9f, false, false);
            return hook;
        }

        private static FishingFishView CreateFishPrefab()
        {
            GameObject root = new GameObject("Fish · replace Body with a 3D model later");
            FishingFishView fish = root.AddComponent<FishingFishView>();
            fish.Body = FishingArtBuilder.Shape(root.transform, "Body", FishingArtBuilder.Circle, Vector2.zero, Vector2.one, Color.white, 15);
            fish.ProgressTrack = Rect(root.transform, "Bite progress", 0f, 0.56f, 0.8f, 0.055f, "183E48", 30);
            Transform pivot = Group(fish.ProgressTrack.transform, "Progress pivot");
            pivot.localPosition = new Vector3(-0.5f, 0f, 0f);
            SpriteRenderer fill = FishingArtBuilder.Shape(pivot, "Fill", FishingArtBuilder.Square, new Vector2(0.5f, 0f), Vector2.one, FishingArtBuilder.ColorOf("FFDB82"), 31);
            fish.ProgressBar = pivot;
            fish.ProgressTrack.gameObject.SetActive(false);
            string path = FishingDemoBuilder.Root + "/Fish.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab.GetComponent<FishingFishView>();
        }

        private static Transform Group(Transform parent, string name)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        private static SpriteRenderer Rect(Transform parent, string name, float x, float y, float width, float height, string color, int order)
        {
            return FishingArtBuilder.Shape(parent, name, FishingArtBuilder.Square, new Vector2(x, y), new Vector2(width, height), FishingArtBuilder.ColorOf(color), order);
        }

        private static SpriteRenderer Circle(Transform parent, string name, float x, float y, float width, float height, string color, int order)
        {
            return FishingArtBuilder.Shape(parent, name, FishingArtBuilder.Circle, new Vector2(x, y), new Vector2(width, height), FishingArtBuilder.ColorOf(color), order);
        }

        private static void Mountain(Transform parent, string name, float x, float y, float width, float height, string color, int order)
        {
            FishingArtBuilder.Polygon(parent, name, new Vector2[]
            {
                new Vector2(x - width / 2f, y),
                new Vector2(x - width * 0.1f, y + height),
                new Vector2(x + width / 2f, y)
            }, FishingArtBuilder.ColorOf(color), order);
        }
    }
}
