using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class FishingArtBuilder
    {
        public const string ArtPath = "Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Art";
        public static Sprite Circle { get; private set; }
        public static Sprite Square { get; private set; }
        public static Sprite Water { get; private set; }
        public static Material SpriteMaterial { get; private set; }

        public static Color ColorOf(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }

        public static void Build()
        {
            global::System.IO.Directory.CreateDirectory(ArtPath);
            Circle = Texture("Circle", 128, 128, (x, y) =>
            {
                float alpha = Mathf.Clamp01((63f - Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f))) * 0.7f);
                return new Color(1f, 1f, 1f, alpha);
            }, 128f);
            Square = Texture("Square", 4, 4, (x, y) =>
            {
                return Color.white;
            }, 4f);
            Water = Texture("Water", 4, 512, (x, y) =>
            {
                float t = y / 511f;
                return Color.Lerp(ColorOf("082C43"), ColorOf("39A6A0"), t * t);
            }, 4f);
            string materialPath = ArtPath + "/FishingSprites.mat";
            SpriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (SpriteMaterial == null)
            {
                SpriteMaterial = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(SpriteMaterial, materialPath);
            }
            SpriteMaterial.mainTexture = Square.texture;
            SpriteMaterial.SetColor("_RendererColor", Color.white);
            EditorUtility.SetDirty(SpriteMaterial);
        }

        public static Material MaterialFor(Sprite sprite)
        {
            string path = ArtPath + "/" + sprite.texture.name + "Material.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(material, path);
            }
            // 将精灵与线段/网格的材质分开，防止动态批处理复用错误的贴图。
            material.mainTexture = sprite.texture;
            material.SetColor("_RendererColor", Color.white);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Sprite Fish(string name, Color main, int pattern)
        {
            return Texture(name, 160, 96, (x, y) =>
            {
                Color ink = ColorOf("123C48");
                Color fin = Color.Lerp(main, ink, 0.28f);
                Color color = Color.clear;
                if (Triangle(x, y, new Vector2(42, 47), new Vector2(6, 77), new Vector2(8, 19)))
                {
                    color = ink;
                }
                if (Triangle(x, y, new Vector2(43, 47), new Vector2(11, 71), new Vector2(13, 25)))
                {
                    color = fin;
                }
                if (Triangle(x, y, new Vector2(64, 63), new Vector2(87, 89), new Vector2(112, 59)) || Triangle(x, y, new Vector2(64, 31), new Vector2(87, 10), new Vector2(109, 32)))
                {
                    color = fin;
                }
                if (Ellipse(x, y, 87, 47, 55, 30))
                {
                    color = ink;
                }
                if (Ellipse(x, y, 87, 48, 51, 26))
                {
                    color = Color.Lerp(Color.Lerp(main, ink, 0.28f), main, Mathf.Clamp01((y - 23f) / 40f));
                    if (y < 44)
                    {
                        color = Color.Lerp(color, ColorOf("FFEAC7"), 0.32f);
                    }
                    if (pattern % 3 == 0 && x > 57 && x < 104 && ((x + y / 3) % 20) < 5)
                    {
                        color = Color.Lerp(color, ink, 0.24f);
                    }
                    if (pattern % 3 == 1 && y > 46 && y < 53 && x < 113)
                    {
                        color = Color.Lerp(main, Color.white, 0.58f);
                    }
                    if (pattern % 3 == 2 && (x % 21 - 8) * (x % 21 - 8) + (y % 18 - 9) * (y % 18 - 9) < 7)
                    {
                        color = Color.Lerp(main, ink, 0.35f);
                    }
                }
                if (Ellipse(x, y, 83, 65, 26, 3))
                {
                    color = Color.Lerp(main, Color.white, 0.48f);
                }
                if (Triangle(x, y, new Vector2(98, 42), new Vector2(76, 39), new Vector2(81, 25)))
                {
                    color = fin;
                }
                if (Ellipse(x, y, 120, 55, 9, 10))
                {
                    color = ColorOf("FFF2CE");
                }
                if (Ellipse(x, y, 122, 55, 5, 6))
                {
                    color = ink;
                }
                if (Ellipse(x, y, 124, 58, 1.7f, 2))
                {
                    color = Color.white;
                }
                if (Ellipse(x, y, 139, 43, 5, 1.3f))
                {
                    color = ink;
                }
                return color;
            }, 90f);
        }

        public static SpriteRenderer Shape(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size, Color color, int order)
        {
            GameObject item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = new Vector3(position.x, position.y, 0f);
            item.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
            SpriteRenderer renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            renderer.sharedMaterial = MaterialFor(sprite);
            return renderer;
        }

        public static void Polygon(Transform parent, string name, Vector2[] vertices, Color color, int order)
        {
            string path = ArtPath + "/" + name + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                mesh.name = name;
                AssetDatabase.CreateAsset(mesh, path);
            }
            Vector3[] positions = new Vector3[vertices.Length];
            Color[] colors = new Color[vertices.Length];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[(vertices.Length - 2) * 3];
            for (int i = 0; i < vertices.Length; i++)
            {
                positions[i] = vertices[i];
                colors[i] = color;
            }
            for (int i = 0; i < vertices.Length - 2; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            mesh.Clear();
            mesh.vertices = positions;
            mesh.colors = colors;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            GameObject item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(parent, false);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = SpriteMaterial;
            renderer.sortingOrder = order;
        }

        public static LineRenderer Line(Transform parent, string name, Vector3[] positions, Color color, float width, int order)
        {
            GameObject item = new GameObject(name, typeof(LineRenderer));
            item.transform.SetParent(parent, false);
            LineRenderer line = item.GetComponent<LineRenderer>();
            line.sharedMaterial = SpriteMaterial;
            line.positionCount = positions.Length;
            line.SetPositions(positions);
            line.startColor = color;
            line.endColor = color;
            line.startWidth = width;
            line.endWidth = width;
            line.numCapVertices = 4;
            line.numCornerVertices = 4;
            line.sortingOrder = order;
            return line;
        }

        private static Sprite Texture(string name, int width, int height, global::System.Func<float, float, Color> pixel, float pixelsPerUnit)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = pixel(x, y);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            string path = ArtPath + "/" + name + ".png";
            global::System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static bool Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx;
            float dy = (y - cy) / ry;
            return dx * dx + dy * dy <= 1f;
        }

        private static bool Triangle(float x, float y, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 p = new Vector2(x, y);
            float d1 = Cross(p, a, b);
            float d2 = Cross(p, b, c);
            float d3 = Cross(p, c, a);
            return !((d1 < 0f || d2 < 0f || d3 < 0f) && (d1 > 0f || d2 > 0f || d3 > 0f));
        }

        private static float Cross(Vector2 p, Vector2 a, Vector2 b)
        {
            return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
        }
    }
}
