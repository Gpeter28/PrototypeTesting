using global::System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class FishingTownBuilder
    {
        public const string ArtPath = FishingDemoBuilder.Root + "/Art/Town";
        private static readonly Color Ink = FishingArtBuilder.ColorOf("163F49");
        private static readonly Color Navy = FishingArtBuilder.ColorOf("1C4662");
        private static readonly Color Cream = FishingArtBuilder.ColorOf("FFF2D2");
        private static readonly Color Gold = FishingArtBuilder.ColorOf("FFD477");
        private static Sprite panelSprite;

        [MenuItem("Tools/Peter28/Fishing/安装或选择小镇")]
        public static void InstallMenu()
        {
            if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            {
                throw new global::System.InvalidOperationException("请退出 Play 并保存当前场景后再安装小镇。");
            }
            FishingGame game = UnityEngine.Object.FindFirstObjectByType<FishingGame>();
            if (game == null)
            {
                throw new global::System.InvalidOperationException("请先打开钓鱼演示场景。");
            }
            Install(game);
            EditorSceneManager.SaveScene(game.gameObject.scene);
            Selection.activeGameObject = game.Town.gameObject;
        }

        public static void Install(FishingGame game)
        {
            Sprite backdrop = ImportBackdrop();
            Sprite[] frames = ImportWalk();
            Sprite circle = AssetDatabase.LoadAssetAtPath<Sprite>(FishingDemoBuilder.Root + "/Art/Circle.png");
            Material material = MaterialFor(backdrop, "TownSprites");
            Material fisherMaterial = MaterialFor(frames[0], "TownFisher");
            Material shadowMaterial = MaterialFor(circle, "TownShadow");
            if (game.Town != null)
            {
                FishingTown existing = game.Town;
                SpriteRenderer background = existing.Scenery.transform.Find("Seaside village").GetComponent<SpriteRenderer>();
                background.sprite = backdrop;
                background.sharedMaterial = material;
                existing.WalkFrames = frames;
                existing.PlayerBody.sprite = frames[1];
                existing.PlayerBody.sharedMaterial = fisherMaterial;
                existing.Player.Find("Foot shadow").GetComponent<SpriteRenderer>().sharedMaterial = shadowMaterial;
                EditorUtility.SetDirty(existing);
                EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
                return;
            }
            FishingTown town = new GameObject("Fishing town", typeof(FishingTown)).GetComponent<FishingTown>();
            town.transform.position = new Vector3(70f, 0f, 0f);
            town.Scenery = new GameObject("Town scenery");
            town.Scenery.transform.SetParent(town.transform, false);
            AddSprite(town.Scenery.transform, "Seaside village", backdrop, material, 0);
            town.Player = new GameObject("Fisherman").transform;
            town.Player.SetParent(town.Scenery.transform, false);
            town.Player.localPosition = new Vector3(0f, town.GroundY, 0f);
            SpriteRenderer shadow = AddSprite(town.Player, "Foot shadow", circle, shadowMaterial, 1);
            shadow.color = new Color(0.08f, 0.27f, 0.28f, 0.22f);
            shadow.transform.localScale = new Vector3(1.15f, 0.22f, 1f);
            town.PlayerBody = AddSprite(town.Player, "Animated fisher", frames[1], fisherMaterial, 2);
            town.WalkFrames = frames;
            town.TownCamera = new GameObject("Town camera", typeof(Camera)).GetComponent<Camera>();
            town.TownCamera.transform.SetParent(town.transform, false);
            town.TownCamera.transform.localPosition = new Vector3(0f, 0f, -10f);
            town.TownCamera.orthographic = true;
            town.TownCamera.orthographicSize = 9f;
            town.TownCamera.clearFlags = CameraClearFlags.SolidColor;
            town.TownCamera.backgroundColor = FishingArtBuilder.ColorOf("72DBEB");
            town.TownCamera.nearClipPlane = 0.1f;
            town.TownCamera.farClipPlane = 50f;
            town.TownCamera.allowHDR = false;
            town.TownCamera.enabled = false;
            town.Hud = BuildHud(town, game);
            game.Town = town;
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        }

        private static Sprite ImportBackdrop()
        {
            string path = ArtPath + "/TownBackdrop.png";
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            importer.spritePixelsPerUnit = texture.width / 32f;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Material MaterialFor(Sprite sprite, string name)
        {
            string path = ArtPath + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = sprite.texture;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        private static Sprite[] ImportWalk()
        {
            string path = ArtPath + "/FisherWalk.png";
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 250f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            Dictionary<string, GUID> oldIds = new Dictionary<string, GUID>();
            foreach (SpriteRect old in provider.GetSpriteRects())
            {
                oldIds[old.name] = old.spriteID;
            }
            SpriteRect[] rects = new SpriteRect[4];
            List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();
            for (int i = 0; i < rects.Length; i++)
            {
                string name = "FisherWalk" + i;
                GUID id = oldIds.TryGetValue(name, out GUID existing) ? existing : GUID.Generate();
                rects[i] = new SpriteRect
                {
                    name = name,
                    rect = new Rect(i * 543f + 70f, 75f, 400f, 600f),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.48f, 0.03f),
                    spriteID = id
                };
                pairs.Add(new SpriteNameFileIdPair(name, id));
            }
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
            provider.Apply();
            importer.SaveAndReimport();
            Sprite[] result = new Sprite[4];
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    for (int i = 0; i < result.Length; i++)
                    {
                        if (sprite.name == "FisherWalk" + i)
                        {
                            result[i] = sprite;
                        }
                    }
                }
            }
            return result;
        }

        private static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Material material, int order)
        {
            SpriteRenderer renderer = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static FishingTownHud BuildHud(FishingTown town, FishingGame game)
        {
            FishingHudBuilder.SetFont(game.Hud.Wallet.font);
            panelSprite = game.Hud.BaitButton.image.sprite;
            FishingTownHud hud = new GameObject("Town HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(FishingTownHud)).GetComponent<FishingTownHud>();
            hud.transform.SetParent(town.transform, false);
            Canvas canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = town.TownCamera;
            canvas.planeDistance = 2f;
            canvas.sortingOrder = 1000;
            canvas.enabled = false;
            CanvasScaler scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            RectTransform root = (RectTransform)hud.transform;
            TMP_Text title = FishingHudBuilder.Text(root, "潮汐小镇", 32f, 24f, 560f, 56f, 42f, Ink);
            title.fontStyle = FontStyles.Bold;
            FishingHudBuilder.Text(root, "T I D E W A T E R   /   每次归来，都向前一点", 35f, 85f, 630f, 26f, 16f, Ink);
            hud.Progress = FishingHudBuilder.Text(root, "", 35f, 124f, 630f, 30f, 19f, Ink);
            RectTransform wallet = Panel(root, "Wallet", 0f, 27f, 260f, 62f, Navy);
            wallet.anchorMin = Vector2.one;
            wallet.anchorMax = Vector2.one;
            wallet.pivot = Vector2.one;
            wallet.anchoredPosition = new Vector2(-32f, -27f);
            hud.Wallet = FishingHudBuilder.Text(wallet, "", 24f, 12f, 220f, 38f, 26f, Cream);
            hud.SoundButton = Button(root, "声音 开 [M]", 0f, 0f, 160f, 34f, Navy, Cream, 16f, out hud.SoundLabel);
            RectTransform sound = (RectTransform)hud.SoundButton.transform;
            sound.anchorMin = Vector2.one;
            sound.anchorMax = Vector2.one;
            sound.pivot = Vector2.one;
            sound.anchoredPosition = new Vector2(-32f, -104f);
            hud.WorkshopButton = Button(root, "装备工坊 →", 0f, 0f, 202f, 46f, Navy, Cream, 20f, out hud.WorkshopLabel);
            hud.DockButton = Button(root, "出海码头 →", 0f, 0f, 202f, 46f, Navy, Cream, 20f, out hud.DockLabel);
            hud.NearbyColor = FishingArtBuilder.ColorOf("277B82");
            hud.DistantColor = Navy;
            hud.InteractButton = Button(root, "", 0f, 0f, 570f, 54f, Gold, Ink, 20f, out hud.Prompt);
            RectTransform action = (RectTransform)hud.InteractButton.transform;
            action.anchorMin = new Vector2(0.5f, 0f);
            action.anchorMax = action.anchorMin;
            action.pivot = new Vector2(0.5f, 0f);
            action.anchoredPosition = new Vector2(100f, 100f);
            RectTransform receipt = Panel(root, "Trip receipt", 0f, 0f, 430f, 86f, Navy);
            receipt.anchorMin = Vector2.zero;
            receipt.anchorMax = Vector2.zero;
            receipt.pivot = Vector2.zero;
            receipt.anchoredPosition = new Vector2(32f, 100f);
            hud.Receipt = receipt.gameObject.AddComponent<CanvasGroup>();
            hud.ReceiptText = FishingHudBuilder.Text(receipt, "", 18f, 12f, 394f, 62f, 19f, Cream);
            RectTransform footer = Panel(root, "Town controls", 0f, 0f, 1600f, 72f, Navy);
            footer.anchorMin = Vector2.zero;
            footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = Vector2.zero;
            footer.anchoredPosition = Vector2.zero;
            footer.sizeDelta = new Vector2(0f, 72f);
            FishingHudBuilder.Text(footer, "A / D 或 ← / → 移动   ·   点击地面行走   ·   E 互动", 32f, 20f, 800f, 34f, 19f, Cream);
            TMP_Text shortcuts = FishingHudBuilder.Text(footer, "U 前往工坊     SPACE 前往码头", 0f, 0f, 460f, 34f, 18f, Gold);
            shortcuts.alignment = TextAlignmentOptions.MidlineRight;
            shortcuts.rectTransform.anchorMin = Vector2.one;
            shortcuts.rectTransform.anchorMax = Vector2.one;
            shortcuts.rectTransform.pivot = Vector2.one;
            shortcuts.rectTransform.anchoredPosition = new Vector2(-32f, -20f);
            return hud;
        }

        private static RectTransform Panel(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            RectTransform panel = FishingHudBuilder.Panel(parent, name, x, y, width, height, color);
            Image image = panel.GetComponent<Image>();
            image.sprite = panelSprite;
            image.type = Image.Type.Sliced;
            return panel;
        }

        private static Button Button(Transform parent, string value, float x, float y, float width, float height, Color background, Color text, float size, out TMP_Text label)
        {
            Button button = FishingHudBuilder.Button(parent, value, x, y, width, height, background, text, size, out label);
            button.image.sprite = panelSprite;
            button.image.type = Image.Type.Sliced;
            return button;
        }
    }
}
