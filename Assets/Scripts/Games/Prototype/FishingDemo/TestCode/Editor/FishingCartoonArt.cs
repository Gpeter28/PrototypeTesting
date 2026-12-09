using global::System.Collections.Generic;
using global::System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class FishingCartoonArt
    {
        public const string Root = FishingDemoBuilder.Root + "/Art/Cartoon";

        public static void Apply(FishingGame game)
        {
            if (EditorApplication.isPlaying)
            {
                throw new global::System.InvalidOperationException("请退出 Play Mode 后应用美术。");
            }
            string fishPath = Root + "/CartoonFish.png";
            string bayPath = Root + "/CartoonBay.png";
            if (!File.Exists(fishPath) || !File.Exists(bayPath))
            {
                return;
            }
            AssetDatabase.ImportAsset(fishPath);
            AssetDatabase.ImportAsset(bayPath);
            Texture2D fishTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(fishPath);
            Rect[] fishRects = new Rect[6];
            string[] fishNames = new string[6];
            for (int i = 0; i < 6; i++)
            {
                fishRects[i] = new Rect(i % 3 * fishTexture.width / 3f, (1 - i / 3) * fishTexture.height / 2f, fishTexture.width / 3f, fishTexture.height / 2f);
                fishNames[i] = "CartoonFish" + i;
            }
            Sprite[] fish = Slice(fishPath, fishNames, fishRects, fishTexture.width / 6f);
            Material fishMaterial = MaterialFor(fish[0].texture, "CartoonFish");
            for (int i = 0; i < game.Balance.Species.Length; i++)
            {
                FishSpecies species = game.Balance.Species[i];
                species.Sprite = fish[i % fish.Length];
                species.Material = fishMaterial;
                EditorUtility.SetDirty(species);
                AssetDatabase.SaveAssetIfDirty(species);
            }
            Texture2D bay = AssetDatabase.LoadAssetAtPath<Texture2D>(bayPath);
            // The illustration's surface is at pixel 220 from its top. Fit the two bands
            // independently to preserve the game's exact 20% shore / 80% water split.
            float shorePixels = bay.height * (220f / 941f);
            Sprite[] bands = Slice(bayPath, new string[]
            {
                "CartoonShore", "CartoonWater"
            }, new Rect[]
            {
                new Rect(0f, bay.height - shorePixels, bay.width, shorePixels),
                new Rect(0f, 0f, bay.width, bay.height - shorePixels)
            }, 100f);
            Transform world = game.World.transform;
            foreach (Transform child in world)
            {
                if (child.name.StartsWith("01 ") || child.name.StartsWith("02 ") || child.name.StartsWith("03 "))
                {
                    child.gameObject.SetActive(false);
                }
            }
            game.World.Kelp = new Transform[0];
            game.World.Wavelets = new Transform[0];
            FishingCartoonBackdrop backdrop = game.World.GetComponentInChildren<FishingCartoonBackdrop>(true);
            if (backdrop == null)
            {
                GameObject item = new GameObject("Cartoon bay illustration", typeof(FishingCartoonBackdrop));
                item.transform.SetParent(world, false);
                backdrop = item.GetComponent<FishingCartoonBackdrop>();
            }
            Material bayMaterial = MaterialFor(bands[0].texture, "CartoonBay");
            backdrop.Shore = Band(backdrop.transform, "Shore", bands[0], bayMaterial);
            backdrop.Water = Band(backdrop.transform, "Underwater", bands[1], bayMaterial);
            backdrop.WorldCamera = game.World.WorldCamera;
            backdrop.PlayerHook = game.World.PlayerHook;
            backdrop.Fit();
            foreach (Transform bubble in game.World.Bubbles)
            {
                bubble.GetComponent<SpriteRenderer>().color = new Color(0.82f, 1f, 1f, 0.5f);
            }
            game.World.PlayerHook.FishingLine.startWidth = 0.035f;
            game.World.PlayerHook.FishingLine.endWidth = 0.035f;
            game.World.PlayerHook.RadiusRing.startWidth = 0.035f;
            game.World.PlayerHook.RadiusRing.endWidth = 0.035f;
            string prefabPath = AssetDatabase.GetAssetPath(game.World.FishPrefab);
            GameObject prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            FishingFishView view = prefab.GetComponent<FishingFishView>();
            view.ProgressTrack.transform.localPosition = new Vector3(0f, 0.87f, 0f);
            PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
            PrefabUtility.UnloadPrefabContents(prefab);
            StyleHud(game.Hud);
            game.UpgradeScreen.Theme = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.StyleSheet>(Root + "/FishingCartoon.uss");
            EditorUtility.SetDirty(game.UpgradeScreen);
            EditorUtility.SetDirty(game.World);
            EditorUtility.SetDirty(backdrop);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        }

        private static Sprite[] Slice(string path, string[] names, Rect[] rectangles, float pixelsPerUnit)
        {
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            ISpriteFrameEditCapability capability = provider.GetDataProvider<ISpriteFrameEditCapability>();
            if (capability == null || !capability.GetEditCapability().HasCapability(EEditCapability.CreateAndDeleteSprite))
            {
                throw new global::System.InvalidOperationException("此导入器不支持精灵切片。");
            }
            Dictionary<string, GUID> oldIds = new Dictionary<string, GUID>();
            foreach (SpriteRect old in provider.GetSpriteRects())
            {
                oldIds[old.name] = old.spriteID;
            }
            SpriteRect[] rects = new SpriteRect[names.Length];
            List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();
            for (int i = 0; i < names.Length; i++)
            {
                GUID id = oldIds.TryGetValue(names[i], out GUID existing) ? existing : GUID.Generate();
                rects[i] = new SpriteRect
                {
                    name = names[i],
                    rect = rectangles[i],
                    alignment = SpriteAlignment.Center,
                    pivot = Vector2.one * 0.5f,
                    spriteID = id
                };
                pairs.Add(new SpriteNameFileIdPair(names[i], id));
            }
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
            provider.Apply();
            importer.SaveAndReimport();
            Sprite[] sprites = new Sprite[names.Length];
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    int index = global::System.Array.IndexOf(names, sprite.name);
                    if (index >= 0)
                    {
                        sprites[index] = sprite;
                    }
                }
            }
            return sprites;
        }

        private static Material MaterialFor(Texture texture, string name)
        {
            string path = Root + "/" + name + ".mat";
            Shader shader = name == "CartoonBay" ? Shader.Find("Peter28/Fishing/Cartoon Water") : Shader.Find("Sprites/Default");
            if (shader == null)
            {
                throw new global::System.InvalidOperationException("缺少卡通背景 Shader，请检查美术资源导入。");
            }
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.mainTexture = texture;
            material.SetColor("_RendererColor", Color.white);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        private static SpriteRenderer Band(Transform root, string name, Sprite sprite, Material material)
        {
            Transform child = root.Find(name);
            if (child == null)
            {
                child = new GameObject(name, typeof(SpriteRenderer)).transform;
                child.SetParent(root, false);
            }
            SpriteRenderer renderer = child.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = -80;
            return renderer;
        }

        private static void StyleHud(FishingHud hud)
        {
            Sprite rounded = RoundedPanel();
            foreach (Image image in hud.GetComponentsInChildren<Image>(true))
            {
                RectTransform rect = image.rectTransform;
                if (rect.rect.width < 60f || rect.rect.height < 25f || image.color.a < 0.2f || image.type == Image.Type.Filled)
                {
                    continue;
                }
                image.sprite = rounded;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f;
                Color original = image.color;
                image.color = original.r > 0.6f ? FishingArtBuilder.ColorOf("FFD270") : FishingArtBuilder.ColorOf("1A4769");
                Outline outline = image.GetComponent<Outline>();
                if (outline == null)
                {
                    outline = image.gameObject.AddComponent<Outline>();
                }
                outline.effectColor = FishingArtBuilder.ColorOf("10374E");
                outline.effectDistance = new Vector2(2f, -3f);
            }
            foreach (TMPro.TMP_Text text in hud.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (text.color.r > 0.55f && text.color.g > 0.55f && text.color.b > 0.45f)
                {
                    text.color = FishingArtBuilder.ColorOf("FFF5DA");
                }
            }
            hud.CollectionLabel.color = FishingArtBuilder.ColorOf("10374E");
            hud.DepthLabel.color = FishingArtBuilder.ColorOf("10374E");
        }

        private static Sprite RoundedPanel()
        {
            string path = Root + "/RoundedPanel.png";
            if (!File.Exists(path))
            {
                Texture2D texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++)
                {
                    for (int x = 0; x < 64; x++)
                    {
                        Vector2 corner = new Vector2(Mathf.Max(Mathf.Abs(x - 31.5f) - 17f, 0f), Mathf.Max(Mathf.Abs(y - 31.5f) - 17f, 0f));
                        float alpha = Mathf.Clamp01(14f - corner.magnitude);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(20f, 20f, 20f, 20f);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
