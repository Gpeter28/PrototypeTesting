using Peter28.System.SkillSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Peter28.System.OrbitRogue
{
    public static class OrbitDemoBuilder
    {
        public const string Root = "Assets/System/OrbitRogue/TestCode";
        public const string ScenePath = Root + "/OrbitRogue.unity";

        [MenuItem("Tools/Peter28/Orbit Rogue/Open prototype")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Tools/Peter28/Orbit Rogue/Create prototype")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                throw new global::System.InvalidOperationException("Exit Play Mode before building the scene.");
            }
            global::System.IO.Directory.CreateDirectory(Root + "/Art");
            AssetDatabase.Refresh();
            if (!Application.isBatchMode && UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            {
                throw new global::System.InvalidOperationException("Save the current scene before creating the prototype.");
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
            Material stone = MaterialAsset("Stone", "Universal Render Pipeline/Lit", new Color(0.18f, 0.25f, 0.28f));
            Material tile = MaterialAsset("Tile", "Universal Render Pipeline/Lit", new Color(0.3f, 0.36f, 0.36f));
            Material moss = MaterialAsset("Moss", "Universal Render Pipeline/Lit", new Color(0.17f, 0.32f, 0.28f));
            Material gold = MaterialAsset("Gold", "Universal Render Pipeline/Lit", new Color(0.68f, 0.46f, 0.22f));
            Material glow = MaterialAsset("Teal glow", "Universal Render Pipeline/Lit", new Color(0.15f, 0.85f, 0.8f));
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", new Color(0.1f, 0.8f, 0.7f) * 2f);
            Material sprites = MaterialAsset("Pixel sprites", "Universal Render Pipeline/Particles/Unlit", Color.white);
            sprites.SetFloat("_Surface", 1f);
            sprites.SetFloat("_Blend", 0f);
            sprites.SetFloat("_AlphaClip", 1f);
            sprites.SetFloat("_Cutoff", 0.1f);
            sprites.SetFloat("_Cull", 0f);
            sprites.SetFloat("_ZWrite", 1f);
            sprites.EnableKeyword("_ALPHATEST_ON");
            sprites.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            sprites.renderQueue = 2450;
            Material effects = MaterialAsset("Effects", "Universal Render Pipeline/Particles/Unlit", Color.white);
            Sprite hero = PixelSprite("Wanderer", false);
            Sprite guardian = PixelSprite("Guardian", true);
            Block("Floating foundation", new Vector3(0f, -0.65f, 0f), new Vector3(29f, 1.2f, 29f), stone);
            for (int x = -6; x <= 6; x++)
            {
                for (int z = -6; z <= 6; z++)
                {
                    Material material = (x + z) % 3 == 0 ? moss : tile;
                    Block("Flagstone", new Vector3(x * 2f, -0.06f, z * 2f), new Vector3(1.94f, 0.12f, 1.94f), material);
                }
            }
            Block("North boundary", new Vector3(0f, 0.5f, 14f), new Vector3(29f, 1f, 0.7f), stone);
            Block("South boundary", new Vector3(0f, 0.5f, -14f), new Vector3(29f, 1f, 0.7f), stone);
            Block("East boundary", new Vector3(14f, 0.5f, 0f), new Vector3(0.7f, 1f, 29f), stone);
            Block("West boundary", new Vector3(-14f, 0.5f, 0f), new Vector3(0.7f, 1f, 29f), stone);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f;
                Vector3 position = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 12f;
                Block("Pillar base", position + Vector3.up * 0.2f, new Vector3(1.4f, 0.4f, 1.4f), stone);
                Block("Broken pillar", position + Vector3.up * 1.45f, new Vector3(0.9f, 2.5f, 0.9f), i % 2 == 0 ? stone : moss);
                Block("Pillar crown", position + Vector3.up * 2.75f, new Vector3(1.25f, 0.25f, 1.25f), gold);
                Block("Rune lantern", position + Vector3.up * 3.1f, Vector3.one * 0.4f, glow);
                Light lantern = new GameObject("Lantern light", typeof(Light)).GetComponent<Light>();
                lantern.transform.position = position + Vector3.up * 3f;
                lantern.type = LightType.Point;
                lantern.color = new Color(0.25f, 1f, 0.8f);
                lantern.range = 5f;
                lantern.intensity = 3f;
            }
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI / 2f + Mathf.PI / 4f;
                Vector3 position = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 6f;
                Block("Cover rubble", position + Vector3.up * 0.55f, new Vector3(1.5f, 1.1f, 1.3f), moss);
                Block("Rubble cap", position + Vector3.up * 1.15f, new Vector3(1.6f, 0.15f, 1.4f), tile);
            }
            GameObject cameraObject = new GameObject("Orbit camera", typeof(Camera), typeof(AudioListener), typeof(OrbitCamera));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 43f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 150f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.065f, 0.09f);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            OrbitCamera rig = cameraObject.GetComponent<OrbitCamera>();
            Light sun = new GameObject("Dusk sun", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            sun.color = new Color(1f, 0.84f, 0.65f);
            sun.intensity = 1.8f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.4f, 0.48f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = camera.backgroundColor;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 32f;
            RenderSettings.fogEndDistance = 65f;
            Volume volume = new GameObject("Atmosphere", typeof(Volume)).GetComponent<Volume>();
            volume.isGlobal = true;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Bloom bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1f);
            Vignette vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.26f);
            profile = SaveAsset(profile, Root + "/Art/Atmosphere.asset");
            volume.sharedProfile = profile;
            GameObject playerObject = new GameObject("Wanderer", typeof(CharacterController), typeof(OrbitPlayer), typeof(OrbitActorView));
            CharacterController controller = playerObject.GetComponent<CharacterController>();
            controller.height = 1.6f;
            controller.radius = 0.35f;
            controller.center = Vector3.up * 0.8f;
            OrbitPlayer player = playerObject.GetComponent<OrbitPlayer>();
            player.MeleeSkill = AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/System/SkillSystem/TestCode/Skills/OrbitSlash.asset");
            GameObject visual = new GameObject("Pixel billboard", typeof(SpriteRenderer));
            visual.transform.SetParent(playerObject.transform, false);
            visual.transform.localPosition = Vector3.up * 0.85f;
            SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
            renderer.sprite = hero;
            renderer.sharedMaterial = sprites;
            OrbitActorView view = playerObject.GetComponent<OrbitActorView>();
            view.Sprite = renderer;
            view.Visual = visual.transform;
            view.CameraRig = rig;
            player.View = view;
            player.CameraRig = rig;
            rig.Target = playerObject.transform;
            camera.transform.rotation = Quaternion.Euler(rig.Pitch, rig.Yaw, 0f);
            camera.transform.position = Vector3.up - camera.transform.forward * rig.Distance;
            OrbitGame game = new GameObject("Expedition", typeof(OrbitGame)).GetComponent<OrbitGame>();
            game.Player = player;
            game.CameraRig = rig;
            game.EnemySprite = guardian;
            game.SpriteMaterial = sprites;
            game.EffectMaterial = effects;
            player.Game = game;
            PanelSettings panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1440, 900);
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "/OrbitTheme.tss");
            panel = SaveAsset(panel, Root + "/OrbitPanel.asset");
            GameObject hudObject = new GameObject("Expedition HUD", typeof(UIDocument));
            UIDocument document = hudObject.GetComponent<UIDocument>();
            document.panelSettings = panel;
            VisualTreeAsset tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "/OrbitHud.uxml");
            document.visualTreeAsset = tree;
            OrbitHud hud = hudObject.AddComponent<OrbitHud>();
            hud.Game = game;
            game.Hud = hud;
            EditorSceneManager.SaveScene(scene, ScenePath);
            var buildScenes = new global::System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!buildScenes.Exists(entry => entry.path == ScenePath))
            {
                buildScenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = buildScenes.ToArray();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("ORBIT_ROGUE_BUILD_OK " + ScenePath);
        }

        private static void Block(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.position = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static Material MaterialAsset(string name, string shaderName, Color color)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new global::System.InvalidOperationException("Missing shader: " + shaderName);
            }
            Material material = new Material(shader);
            material.name = name;
            material.color = color;
            return SaveAsset(material, Root + "/Art/" + name + ".mat");
        }

        private static T SaveAsset<T>(T asset, string path) where T : Object
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(asset, existing);
                Object.DestroyImmediate(asset);
                return existing;
            }
            else
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }
        }

        private static Sprite PixelSprite(string name, bool enemy)
        {
            string path = Root + "/Art/" + name + ".png";
            Texture2D texture = new Texture2D(24, 32, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[24 * 32];
            texture.SetPixels(pixels);
            Color outline = new Color(0.05f, 0.09f, 0.15f);
            Color cloak = enemy ? new Color(0.63f, 0.24f, 0.28f) : new Color(0.12f, 0.65f, 0.62f);
            Color light = enemy ? new Color(0.93f, 0.44f, 0.35f) : new Color(0.4f, 0.95f, 0.85f);
            RectPixels(texture, 6, 2, 5, 7, outline);
            RectPixels(texture, 13, 2, 5, 7, outline);
            RectPixels(texture, 7, 3, 3, 6, new Color(0.27f, 0.3f, 0.4f));
            RectPixels(texture, 14, 3, 3, 6, new Color(0.27f, 0.3f, 0.4f));
            RectPixels(texture, 4, 8, 16, 15, outline);
            RectPixels(texture, 5, 9, 14, 13, cloak);
            RectPixels(texture, 6, 11, 3, 10, light);
            RectPixels(texture, 7, 22, 11, 8, outline);
            RectPixels(texture, 8, 23, 9, 6, cloak);
            RectPixels(texture, 9, 23, 7, 4, new Color(0.9f, 0.75f, 0.52f));
            RectPixels(texture, 9, 24, 2, 1, outline);
            RectPixels(texture, 14, 24, 2, 1, outline);
            RectPixels(texture, 5, 10, 14, 2, new Color(0.75f, 0.52f, 0.22f));
            RectPixels(texture, 19, 7, 2, 16, new Color(0.84f, 0.91f, 0.91f));
            RectPixels(texture, 17, 11, 6, 2, new Color(0.85f, 0.6f, 0.26f));
            texture.Apply();
            global::System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 18f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void RectPixels(Texture2D texture, int x, int y, int width, int height, Color color)
        {
            for (int row = y; row < y + height; row++)
            {
                for (int column = x; column < x + width; column++)
                {
                    texture.SetPixel(column, row, color);
                }
            }
        }
    }
}
