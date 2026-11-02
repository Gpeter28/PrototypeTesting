using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Peter28.System.FogOfWarSystem
{
    public static class FogDemoBuilder
    {
        private const string Root = "Assets/System/FogOfWarSystem/TestCode";
        private static Material ground;
        private static Material wall;
        private static Material lowWall;
        private static Material block;
        private static Material player;
        private static Material enemy;
        private static Material accent;

        [MenuItem("Tools/Peter28/Fog of War/Create Both Demo Scenes")]
        public static void BuildBoth()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new global::System.InvalidOperationException("Exit Play Mode before generating fog demos.");
            }

            Scene previous = SceneManager.GetActiveScene();
            if (previous.isDirty || string.IsNullOrEmpty(previous.path))
            {
                throw new global::System.InvalidOperationException("Save the current scene before generating fog demos.");
            }

            string previousPath = previous.path;
            bool restoreDemo = previousPath == Root + "/FogFlatDemo.unity"
                || previousPath == Root + "/FogHeightDemo.unity";
            if (restoreDemo)
            {
                Scene staging = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                EditorSceneManager.SaveScene(staging, Root + "/Editor/FogBuilderStaging.unity");
                EditorSceneManager.SetActiveScene(staging);
                EditorSceneManager.CloseScene(previous, true);
                previous = staging;
            }

            Directory.CreateDirectory(Root + "/Art");
            AssetDatabase.Refresh();
            ground = GetMaterial("Ground", new Color(0.24f, 0.43f, 0.40f), 1f, 0f);
            wall = GetMaterial("Wall", new Color(0.61f, 0.66f, 0.67f), 0f, 0f);
            lowWall = GetMaterial("LowWall", new Color(0.78f, 0.53f, 0.28f), 0f, 0f);
            block = GetMaterial("Block", new Color(0.38f, 0.49f, 0.55f), 0f, 0f);
            player = GetMaterial("Scout", new Color(0.23f, 0.95f, 0.77f), 0f, 0.65f, 0f);
            enemy = GetMaterial("Enemy", new Color(0.97f, 0.32f, 0.24f), 0f, 0.3f, 0f);
            accent = GetMaterial("Station", new Color(0.85f, 0.72f, 0.35f), 0f, 0.25f);
            PanelSettings panel = GetPanel();
            BuildScene(false, panel);
            BuildScene(true, panel);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SetActiveScene(previous);
            if (restoreDemo)
            {
                Scene restored = EditorSceneManager.OpenScene(previousPath, OpenSceneMode.Additive);
                EditorSceneManager.SetActiveScene(restored);
                EditorSceneManager.CloseScene(previous, true);
                AssetDatabase.DeleteAsset(Root + "/Editor/FogBuilderStaging.unity");
            }

            Debug.Log("Fog demos created: FogFlatDemo.unity and FogHeightDemo.unity. Existing scene preserved.");
        }

        private static void BuildScene(bool elevated, PanelSettings panel)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);
            GameObject root = new GameObject(elevated ? "Height fog demo" : "Flat fog demo");
            FogWorld world = root.AddComponent<FogWorld>();
            world.UseHeight = elevated;
            FogDemo demo = root.AddComponent<FogDemo>();
            demo.ElevatedTerrain = elevated;

            GameObject terrain = new GameObject("Ground - single-surface heightfield");
            terrain.transform.SetParent(root.transform);
            Mesh mesh = FogDemoTerrain.CreateMesh(elevated);
            string meshPath = Root + "/Art/" + (elevated ? "HeightGround.asset" : "FlatGround.asset");
            Mesh existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existingMesh == null)
            {
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            else
            {
                EditorUtility.CopySerialized(mesh, existingMesh);
                Object.DestroyImmediate(mesh);
                mesh = existingMesh;
            }

            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrain.AddComponent<MeshRenderer>().sharedMaterial = ground;
            demo.GroundCollider = terrain.AddComponent<MeshCollider>();
            demo.GroundCollider.sharedMesh = mesh;

            CreateObstacle(root.transform, "South boundary", 0f, -19.5f, 47f, 0.7f, 2.4f, elevated, wall);
            CreateObstacle(root.transform, "North boundary", 0f, 19.5f, 47f, 0.7f, 2.4f, elevated, wall);
            CreateObstacle(root.transform, "West boundary", -23.5f, 0f, 0.7f, 39f, 2.4f, elevated, wall);
            CreateObstacle(root.transform, "East boundary", 23.5f, 0f, 0.7f, 39f, 2.4f, elevated, wall);
            CreateObstacle(root.transform, "Low wall - height comparison", -8f, -8f, 0.8f, 8f,
                elevated ? 0.8f : 2.8f, elevated, lowWall);
            CreateObstacle(root.transform, "High wall", -8f, 5f, 0.8f, 11f, 4f, elevated, wall);
            CreateObstacle(root.transform, "Courtyard north", -15f, 2f, 10f, 0.8f, 2.8f, elevated, wall);
            CreateObstacle(root.transform, "Courtyard south", -15f, -14f, 10f, 0.8f, 2.8f, elevated, wall);
            CreateObstacle(root.transform, "East corridor A", 12f, -8f, 9f, 0.8f, 2.8f, elevated, wall);
            CreateObstacle(root.transform, "East corridor B", 16f, -3f, 0.8f, 9f, 2.8f, elevated, wall);
            CreateObstacle(root.transform, "Northern wall west", -2f, 13f, 8f, 0.8f, 2.8f, elevated, wall);
            CreateObstacle(root.transform, "Northern wall east - gap", 10f, 13f, 8f, 0.8f, 2.8f, elevated, wall);
            CreateObstacle(root.transform, "Plateau low barrier", 18.5f, 8f, 0.8f, 7f,
                elevated ? 0.8f : 2.8f, elevated, lowWall);

            global::System.Random random = new global::System.Random(2806);
            int count = 0;
            for (int z = -16; z <= 16; z += 4)
            {
                for (int x = -20; x <= 20; x += 4)
                {
                    if (random.NextDouble() < 0.22 || IsStationNear(x, z)
                        || (x > -21 && x < -9 && z > -13 && z < 1)
                        || (x > -3 && x < 7 && Mathf.Abs(z) < 3))
                    {
                        continue;
                    }

                    float sizeX = random.NextDouble() < 0.5 ? 1f : 1.5f;
                    float sizeZ = random.NextDouble() < 0.5 ? 1f : 2f;
                    float height = elevated ? 0.8f + Mathf.Abs(x * 17 + z * 11) % 37 * 0.1f : 2.8f;
                    CreateObstacle(root.transform, "Block " + count, x, z, sizeX, sizeZ,
                        height, elevated, block);
                    count++;
                }
            }

            demo.Player = CreateScout(root.transform, "Player scout", -13f, -8f, elevated, player);
            demo.Player.Radius = 11f;
            demo.Beacon = CreateScout(root.transform, "Optional ally beacon", 15f, 8f, elevated, player);
            demo.Beacon.Radius = 7f;
            CreateStation(root.transform, -13f, -8f, elevated);
            CreateStation(root.transform, 2f, 0f, elevated);
            CreateStation(root.transform, 15f, 8f, elevated);
            CreateEnemy(root.transform, world, -5f, -8f, elevated);
            CreateEnemy(root.transform, world, -5f, 6f, elevated);
            CreateEnemy(root.transform, world, 7f, 1f, elevated);
            CreateEnemy(root.transform, world, 15f, 10f, elevated);
            CreateEnemy(root.transform, world, 20f, 8f, elevated);
            CreateEnemy(root.transform, world, -15f, -5f, elevated);

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.transform.SetParent(root.transform);
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.orthographic = true;
            camera.orthographicSize = 24f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 180f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.012f, 0.021f, 0.035f);
            camera.transform.position = new Vector3(0f, 49f, -38f);
            camera.transform.LookAt(new Vector3(0f, 0f, 1f));
            UniversalAdditionalCameraData cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = false;
            demo.DemoCamera = camera;

            GameObject lightObject = new GameObject("Sun");
            lightObject.transform.SetParent(root.transform);
            Light sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.None;
            lightObject.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.4f, 0.5f, 0.55f);

            GameObject hudObject = new GameObject("Fog demo HUD");
            hudObject.transform.SetParent(root.transform);
            UIDocument document = hudObject.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "/FogDemo.uxml");
            demo.Hud = document;
            string scenePath = Root + (elevated ? "/FogHeightDemo.unity" : "/FogFlatDemo.unity");
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorSceneManager.CloseScene(scene, true);
        }

        private static Material GetMaterial(string name, Color color, float grid, float emission, float fogResponse = 1f)
        {
            string path = Root + "/Art/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Peter28/FogOfWar/Surface");
            if (shader == null)
            {
                throw new global::System.InvalidOperationException("Fog surface shader was not imported.");
            }

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_GridAmount", grid);
            material.SetFloat("_Emission", emission);
            material.SetFloat("_FogResponse", fogResponse);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static PanelSettings GetPanel()
        {
            string path = Root + "/FogDemoPanel.asset";
            PanelSettings panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, path);
            }

            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1440, 900);
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "/FogDemoTheme.tss");
            EditorUtility.SetDirty(panel);
            return panel;
        }

        private static bool IsStationNear(float x, float z)
        {
            Vector2 point = new Vector2(x, z);
            return Vector2.Distance(point, new Vector2(-13f, -8f)) < 2.5f
                || Vector2.Distance(point, new Vector2(2f, 0f)) < 2.5f
                || Vector2.Distance(point, new Vector2(15f, 8f)) < 3f
                || Vector2.Distance(point, new Vector2(-5f, -8f)) < 1.8f
                || Vector2.Distance(point, new Vector2(-5f, 6f)) < 1.8f
                || Vector2.Distance(point, new Vector2(7f, 1f)) < 1.8f
                || Vector2.Distance(point, new Vector2(20f, 8f)) < 1.8f;
        }

        private static void CreateObstacle(Transform parent, string name, float x, float z,
            float width, float depth, float height, bool elevated, Material material)
        {
            float minGround = float.PositiveInfinity;
            float maxGround = float.NegativeInfinity;
            for (int sampleZ = 0; sampleZ <= 4; sampleZ++)
            {
                for (int sampleX = 0; sampleX <= 4; sampleX++)
                {
                    float groundHeight = FogDemoTerrain.Height(x + (sampleX / 4f - 0.5f) * width,
                        z + (sampleZ / 4f - 0.5f) * depth, elevated);
                    minGround = Mathf.Min(minGround, groundHeight);
                    maxGround = Mathf.Max(maxGround, groundHeight);
                }
            }

            float bottom = minGround - 0.2f;
            float top = maxGround + height;
            GameObject obstacle = CreatePrimitive(parent, name, PrimitiveType.Cube,
                new Vector3(x, (bottom + top) * 0.5f, z), new Vector3(width, top - bottom, depth), material);
            obstacle.AddComponent<FogDemoObstacle>();
        }

        private static FogRevealer CreateScout(Transform parent, string name, float x,
            float z, bool elevated, Material material)
        {
            GameObject actor = new GameObject(name);
            actor.transform.SetParent(parent);
            actor.transform.position = new Vector3(x, FogDemoTerrain.Height(x, z, elevated), z);
            CreatePrimitive(actor.transform, "Body", PrimitiveType.Capsule,
                actor.transform.position + Vector3.up * 0.85f, new Vector3(0.7f, 0.85f, 0.7f), material);
            return actor.AddComponent<FogRevealer>();
        }

        private static void CreateEnemy(Transform parent, FogWorld world, float x, float z, bool elevated)
        {
            GameObject actor = new GameObject("Enemy sample " + x + ", " + z);
            actor.transform.SetParent(parent);
            actor.transform.position = new Vector3(x, FogDemoTerrain.Height(x, z, elevated), z);
            CreatePrimitive(actor.transform, "Body", PrimitiveType.Capsule,
                actor.transform.position + Vector3.up * 0.8f, new Vector3(0.65f, 0.8f, 0.65f), enemy);
            FogTarget target = actor.AddComponent<FogTarget>();
            target.World = world;
            target.SampleOffset = Vector3.up * 1.2f;
        }

        private static void CreateStation(Transform parent, float x, float z, bool elevated)
        {
            CreatePrimitive(parent, "Relocation station", PrimitiveType.Cylinder,
                new Vector3(x, FogDemoTerrain.Height(x, z, elevated) + 0.035f, z),
                new Vector3(1.6f, 0.03f, 1.6f), accent);
        }

        private static GameObject CreatePrimitive(Transform parent, string name, PrimitiveType type,
            Vector3 position, Vector3 scale, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.SetParent(parent);
            item.transform.position = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            item.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return item;
        }
    }
}
