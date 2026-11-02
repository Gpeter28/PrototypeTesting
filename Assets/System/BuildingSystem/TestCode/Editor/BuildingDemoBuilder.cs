using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Peter28.System.BuildingSystem
{
    public static class BuildingDemoBuilder
    {
        public const string Root = "Assets/System/BuildingSystem/TestCode";
        public const string ScenePath = Root + "/BuildingSandbox.unity";

        [MenuItem("Tools/Peter28/Building/Create 3D Building Sandbox")]
        [CliCommand("building_create_demo", "Create the 3D radial-menu construction sandbox")]
        public static string CreateDemo()
        {
            if (EditorApplication.isPlaying)
            {
                return "Exit Play mode first.";
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    return "Save the open scene before creating the sandbox.";
                }
            }
            global::System.IO.Directory.CreateDirectory(Root + "/Art");
            AssetDatabase.Refresh();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material ground = MaterialAsset("Yard", new Color(0.16f, 0.22f, 0.24f));
            Material sand = MaterialAsset("Sand", new Color(0.51f, 0.43f, 0.31f));
            Material grid = MaterialAsset("Grid", new Color(0.26f, 0.35f, 0.36f));
            Material edge = MaterialAsset("Boundary", new Color(0.24f, 0.86f, 0.73f));
            Material steel = MaterialAsset("Steel", new Color(0.13f, 0.22f, 0.27f));
            Material orange = MaterialAsset("SafetyAmber", new Color(0.94f, 0.4f, 0.13f));
            Material[] palette = new Material[]
            {
                MaterialAsset("Floor", new Color(0.56f, 0.67f, 0.67f)),
                MaterialAsset("Wall", new Color(0.67f, 0.71f, 0.63f)),
                MaterialAsset("Ramp", new Color(0.67f, 0.45f, 0.26f)),
                MaterialAsset("Pillar", new Color(0.28f, 0.49f, 0.56f))
            };
            GameObject world = new GameObject("FIELDWORK / 3D construction yard");
            BuildGeometry.Part(world.transform, "Desert", new Vector3(0f, -0.65f, 0f), new Vector3(160f, 0.3f, 160f), sand, false);
            GameObject pad = BuildGeometry.Part(world.transform, "Buildable ground", new Vector3(0f, -0.25f, 0f), new Vector3(39f, 0.5f, 39f), ground, false);
            pad.AddComponent<BuildSurface>();
            for (int i = 0; i <= 13; i++)
            {
                float coordinate = -19.5f + i * 3f;
                BuildGeometry.Part(world.transform, "Grid X", new Vector3(coordinate, 0.006f, 0f), new Vector3(0.025f, 0.008f, 39f), grid, true);
                BuildGeometry.Part(world.transform, "Grid Z", new Vector3(0f, 0.006f, coordinate), new Vector3(39f, 0.008f, 0.025f), grid, true);
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                BuildGeometry.Part(world.transform, "Yard boundary", new Vector3(sign * 19.5f, 0.02f, 0f), new Vector3(0.1f, 0.04f, 39f), edge, true);
                BuildGeometry.Part(world.transform, "Yard boundary", new Vector3(0f, 0.02f, sign * 19.5f), new Vector3(39f, 0.04f, 0.1f), edge, true);
            }
            GameObject blocker = new GameObject("Obstacle / 不可重叠的集装箱");
            blocker.transform.SetParent(world.transform, false);
            BuildGeometry.Part(blocker.transform, "Cargo", new Vector3(9f, 1.25f, -3f), new Vector3(4.6f, 2.5f, 2.5f), orange, false);
            for (int i = 0; i < 8; i++)
            {
                BuildGeometry.Part(blocker.transform, "Cargo rib", new Vector3(7f + i * 0.57f, 1.3f, -4.28f), new Vector3(0.06f, 2.4f, 0.08f), steel, true);
            }
            BuildGeometry.Part(world.transform, "Raised obstacle", new Vector3(9f, 0.4f, 9f), new Vector3(5f, 0.8f, 5f), steel, false);
            Material foliage = MaterialAsset("Foliage", new Color(0.27f, 0.38f, 0.24f));
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * 27f, 0f, Mathf.Sin(angle) * 27f);
                BuildGeometry.Part(world.transform, "Perimeter post", position + Vector3.up * 0.8f, new Vector3(0.3f, 2.6f, 0.3f), steel, false);
                GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                canopy.name = "Low-poly shrub";
                canopy.transform.SetParent(world.transform, false);
                canopy.transform.position = position + Vector3.up * 2.1f;
                canopy.transform.localScale = new Vector3(3f, 3.8f, 3f);
                canopy.GetComponent<Renderer>().sharedMaterial = foliage;
            }
            GameObject lightObject = new GameObject("Sun");
            Light sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 2.3f;
            sun.color = new Color(1f, 0.9f, 0.73f);
            sun.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.57f, 0.66f, 0.72f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.49f, 0.59f, 0.63f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 75f;
            RenderSettings.fogEndDistance = 150f;
            GameObject cameraObject = new GameObject("Construction Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 48f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 250f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            Quaternion cameraRotation = Quaternion.Euler(48f, 38f, 0f);
            cameraObject.transform.SetPositionAndRotation(cameraRotation * Vector3.back * 37f, cameraRotation);
            UniversalAdditionalCameraData cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = false;
            cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            GameObject session = new GameObject("Building Sandbox");
            BuildingController controller = session.AddComponent<BuildingController>();
            controller.View = camera;
            controller.Materials = palette;
            controller.Trim = steel;
            GameObject previewObject = new GameObject("Ground Preview / 地面预览");
            BuildPreview preview = previewObject.AddComponent<BuildPreview>();
            preview.Valid = GhostMaterial("GhostValid", new Color(0.08f, 0.95f, 0.75f, 0.34f));
            preview.Invalid = GhostMaterial("GhostInvalid", new Color(1f, 0.12f, 0.12f, 0.38f));
            preview.LineMaterial = LineMaterial();
            controller.Preview = preview;
            BuildCamera orbit = cameraObject.AddComponent<BuildCamera>();
            orbit.Controller = controller;
            BuildHud hud = session.AddComponent<BuildHud>();
            hud.Controller = controller;
            // Keep this demo's font resource with the demo rather than depending on another system.
            string fontPath = Root + "/Art/Chinese.ttf";
            if (!global::System.IO.File.Exists(fontPath))
            {
                AssetDatabase.CopyAsset("Assets/SwarmDemo/Art/DemoChinese.ttf", fontPath);
            }
            hud.ChineseFont = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            session.AddComponent<BuildingDemo>().Controller = controller;
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = session;
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.LookAt(Vector3.zero, cameraRotation, 32f);
            }
            return "Created " + ScenePath;
        }

        private static Material MaterialAsset(string name, Color color)
        {
            string path = Root + "/Art/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.18f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material GhostMaterial(string name, Color color)
        {
            Material material = MaterialAsset(name, color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
            return material;
        }

        private static Material LineMaterial()
        {
            string path = Root + "/Art/PreviewLines.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
