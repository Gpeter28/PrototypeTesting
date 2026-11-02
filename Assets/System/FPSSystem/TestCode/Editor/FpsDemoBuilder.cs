using System.Collections.Generic;
using TMPro;
using Unity.AI.Navigation;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Peter28.System.FPSSystem
{
    public static class FpsDemoBuilder
    {
        public const string Root = "Assets/System/FPSSystem/TestCode";
        public const string ScenePath = Root + "/VectorArena.unity";
        private static Material concrete;
        private static Material dark;
        private static Material steel;
        private static Material orange;
        private static Material cyan;
        private static Material white;
        private static TMP_FontAsset font;

        [MenuItem("Tools/Peter28/FPS/Create Vector Arena")]
        [CliCommand("fps_create_demo", "Create and open the Vector FPS arena")]
        public static string CreateDemo()
        {
            if (EditorApplication.isPlaying)
            {
                throw new global::System.InvalidOperationException("Exit Play mode before building the arena.");
            }
            List<Scene> originalScenes = new List<Scene>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene original = SceneManager.GetSceneAt(i);
                if (original.path == ScenePath && original.isDirty)
                {
                    throw new global::System.InvalidOperationException("Save your changes to VectorArena before regenerating it.");
                }
                originalScenes.Add(original);
            }
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            foreach (Scene original in originalScenes)
            {
                if (original.path == ScenePath)
                {
                    EditorSceneManager.CloseScene(original, true);
                }
            }
            global::System.IO.Directory.CreateDirectory(Root + "/Art");
            global::System.IO.Directory.CreateDirectory(Root + "/Prefabs");
            AssetDatabase.Refresh();
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            concrete = MaterialAsset("Concrete", new Color(0.32f, 0.36f, 0.38f), 0f, 0.15f);
            dark = MaterialAsset("Graphite", new Color(0.055f, 0.075f, 0.09f), 0.3f, 0.35f);
            steel = MaterialAsset("Steel", new Color(0.16f, 0.21f, 0.24f), 0.65f, 0.4f);
            orange = MaterialAsset("SignalAmber", new Color(1f, 0.36f, 0.07f), 0.1f, 0.35f, 1.4f);
            cyan = MaterialAsset("SignalCyan", new Color(0.05f, 0.85f, 0.78f), 0.1f, 0.4f, 2f);
            white = MaterialAsset("Bone", new Color(0.74f, 0.77f, 0.72f), 0.2f, 0.4f);
            GameObject environment = new GameObject("VECTOR / Training Architecture");
            BuildArena(environment.transform);
            NavMeshSurface surface = environment.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.12f;
            surface.BuildNavMesh();
            if (surface.navMeshData == null)
            {
                throw new global::System.InvalidOperationException("Navigation bake produced no data.");
            }
            string navPath = Root + "/Art/ArenaNavigation.asset";
            surface.navMeshData.name = "ArenaNavigation";
            NavMeshData existingNav = AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
            if (existingNav != null)
            {
                EditorUtility.CopySerialized(surface.navMeshData, existingNav);
                surface.RemoveData();
                surface.navMeshData = existingNav;
                surface.AddData();
            }
            else
            {
                AssetDatabase.CreateAsset(surface.navMeshData, navPath);
            }
            FpsMotor player = BuildPlayer();
            FpsEnemy prefab = BuildEnemyPrefab();
            GameObject systems = new GameObject("FPS Demo Session");
            FpsSession session = systems.AddComponent<FpsSession>();
            session.Player = player;
            session.Weapon = player.GetComponent<FpsWeapon>();
            session.EnemyPrefab = prefab;
            Vector3[] points = new Vector3[]
            {
                new Vector3(-22f, 0.05f, 15f),
                new Vector3(22f, 0.05f, 15f),
                new Vector3(-10f, 0.05f, 19f),
                new Vector3(10f, 0.05f, 19f),
                new Vector3(0f, 0.05f, 12f)
            };
            session.SpawnPoints = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                GameObject spawn = new GameObject("Spawn " + (i + 1));
                spawn.transform.SetParent(systems.transform);
                spawn.transform.position = points[i];
                session.SpawnPoints[i] = spawn.transform;
            }
            FpsHud hud = systems.AddComponent<FpsHud>();
            hud.Session = session;
            hud.Font = font;
            BuildLighting();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new global::System.InvalidOperationException("Failed to save VectorArena. The generated scene remains open.");
            }
            AssetDatabase.SaveAssets();
            foreach (Scene original in originalScenes)
            {
                if (original.IsValid() && original.isLoaded && !original.isDirty && original != scene)
                {
                    EditorSceneManager.CloseScene(original, true);
                }
            }
            Selection.activeGameObject = player.gameObject;
            SceneView view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                view.LookAt(new Vector3(0f, 1f, 0f), Quaternion.Euler(48f, 0f, 0f), 42f);
            }
            return "Created " + ScenePath + "; baked navigation; player + rifle + enemy prefab + three-wave session.";
        }

        [MenuItem("Tools/Peter28/FPS/Open Vector Arena")]
        public static void OpenDemo()
        {
            EditorSceneManager.OpenScene(ScenePath);
        }

        private static Material MaterialAsset(string name, Color color, float metallic, float smoothness, float emission = 0f, string shaderName = "Universal Render Pipeline/Lit")
        {
            string path = Root + "/Art/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shaderName));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool collidable = true)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            if (!collidable)
            {
                Object.DestroyImmediate(obj.GetComponent<Collider>());
            }
            return obj;
        }

        private static void BuildArena(Transform root)
        {
            Box("Foundation", root, new Vector3(0f, -0.5f, 0f), new Vector3(58f, 1f, 50f), concrete);
            for (int x = -28; x <= 28; x += 4)
            {
                Box("Grid X", root, new Vector3(x, 0.007f, 0f), new Vector3(0.035f, 0.012f, 48f), dark, false);
            }
            for (int z = -24; z <= 24; z += 4)
            {
                Box("Grid Z", root, new Vector3(0f, 0.007f, z), new Vector3(56f, 0.012f, 0.035f), dark, false);
            }
            Box("North wall", root, new Vector3(0f, 4f, 25f), new Vector3(59f, 8f, 1f), dark);
            Box("South wall", root, new Vector3(0f, 3f, -25f), new Vector3(59f, 6f, 1f), dark);
            Box("West wall", root, new Vector3(-29f, 3f, 0f), new Vector3(1f, 6f, 50f), concrete);
            Box("East wall", root, new Vector3(29f, 3f, 0f), new Vector3(1f, 6f, 50f), concrete);
            for (int x = -24; x <= 24; x += 8)
            {
                Box("Wall rib", root, new Vector3(x, 4f, 24.3f), new Vector3(0.35f, 8f, 0.6f), steel);
                Box("Amber wall light", root, new Vector3(x, 5f, 23.9f), new Vector3(0.08f, 4f, 0.08f), orange, false);
            }
            Box("North header", root, new Vector3(0f, 7.6f, 24.3f), new Vector3(58f, 0.12f, 0.15f), cyan, false);
            Box("Deploy line", root, new Vector3(0f, 0.025f, -15f), new Vector3(12f, 0.025f, 0.12f), cyan, false);
            Sign("VECTOR", root, new Vector3(-4.3f, 5f, 23.8f), 2.1f, Color.white);
            Sign("TRAINING SECTOR   /   01", root, new Vector3(-4.1f, 4.1f, 23.8f), 0.36f, new Color(0.4f, 1f, 0.9f));
            for (int side = -1; side <= 1; side += 2)
            {
                Container(root, new Vector3(side * 9f, 0f, 1f), side < 0 ? steel : dark);
                Container(root, new Vector3(side * 16f, 0f, 10f), side < 0 ? dark : steel);
                Box("Cover", root, new Vector3(side * 6f, 0.6f, -9f), new Vector3(3f, 1.2f, 1.3f), steel);
                Box("Cover trim", root, new Vector3(side * 6f, 1.22f, -9f), new Vector3(3f, 0.04f, 1.3f), orange, false);
                Box("Rear cover", root, new Vector3(side * 7f, 0.65f, 15f), new Vector3(2.7f, 1.3f, 1.3f), concrete);
                for (int post = -1; post <= 1; post += 2)
                {
                    Box("Slide tunnel support", root, new Vector3(side * 20f + post * 2.5f, 1f, -4f), new Vector3(0.45f, 2f, 6f), steel);
                }
                Box("Slide tunnel roof", root, new Vector3(side * 20f, 1.45f, -4f), new Vector3(5.5f, 0.5f, 6f), dark);
                Box("Slide marker", root, new Vector3(side * 20f, 1.75f, -7.05f), new Vector3(5.5f, 0.08f, 0.07f), cyan, false);
                Sign("SLIDE", root, new Vector3(side * 20f - 1.3f, 1.6f, -7.08f), 0.4f, Color.white);
            }
            Box("Jump cover", root, new Vector3(0f, 0.55f, 3f), new Vector3(3f, 1.1f, 1f), concrete);
            Box("Jump cover trim", root, new Vector3(0f, 1.12f, 3f), new Vector3(3f, 0.04f, 1f), orange, false);
            Box("Raised platform", root, new Vector3(19f, 1f, -15f), new Vector3(6f, 2f, 5f), steel);
            GameObject ramp = Box("Movement ramp", root, new Vector3(19f, 1f, -9.6f), new Vector3(6f, 0.35f, 6.4f), concrete);
            ramp.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            Box("Platform edge", root, new Vector3(19f, 2.04f, -17.4f), new Vector3(6f, 0.06f, 0.15f), cyan, false);
            Sign("02 / AIR CONTROL", root, new Vector3(16.3f, 2.6f, -17.3f), 0.3f, Color.white);
            for (int i = 0; i < 4; i++)
            {
                Vector3 position = new Vector3(-22f + i * 4f, 0.45f + i * 0.25f, -16f);
                Box("Jump training block", root, position, new Vector3(2f, position.y * 2f, 2f), steel);
                Box("Jump marker", root, position + Vector3.up * (position.y + 0.02f), new Vector3(2f, 0.03f, 0.2f), orange, false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Tower", root, new Vector3(side * 25f, 5f, 22f), new Vector3(3f, 10f, 3f), steel);
                Box("Tower beacon", root, new Vector3(side * 25f, 10.1f, 22f), new Vector3(1f, 0.3f, 1f), cyan, false);
            }
        }

        private static void Container(Transform root, Vector3 position, Material material)
        {
            Transform container = new GameObject("Cargo / cover").transform;
            container.SetParent(root, false);
            container.localPosition = position;
            Box("Cargo shell", container, new Vector3(0f, 1.6f, 0f), new Vector3(5f, 3.2f, 6f), material);
            for (int i = -2; i <= 2; i++)
            {
                Box("Cargo rib", container, new Vector3(i, 1.6f, -3.03f), new Vector3(0.08f, 3.1f, 0.08f), steel, false);
            }
            Box("Cargo stripe", container, new Vector3(0f, 0.7f, -3.06f), new Vector3(4.8f, 0.16f, 0.05f), orange, false);
            Sign("V / 28", container, new Vector3(-1.5f, 2.35f, -3.09f), 0.52f, Color.white);
        }

        private static void Sign(string text, Transform parent, Vector3 position, float fontSize, Color color)
        {
            GameObject obj = new GameObject("Sign / " + text);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            TextMeshPro label = obj.AddComponent<TextMeshPro>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize * 10f;
            label.color = color;
            label.rectTransform.sizeDelta = new Vector2(15f, 3f);
            label.alignment = TextAlignmentOptions.TopLeft;
            label.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static FpsMotor BuildPlayer()
        {
            GameObject obj = new GameObject("Player / Vector Operator");
            obj.layer = 2;
            obj.transform.position = new Vector3(0f, 0.06f, -18f);
            CharacterController controller = obj.AddComponent<CharacterController>();
            controller.radius = 0.32f;
            controller.height = 1.85f;
            controller.center = Vector3.up * 0.925f;
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 50f;
            controller.skinWidth = 0.025f;
            controller.minMoveDistance = 0f;
            FpsHealth health = obj.AddComponent<FpsHealth>();
            health.RegenerationPerSecond = 18f;
            FpsMotor motor = obj.AddComponent<FpsMotor>();
            GameObject cameraObject = new GameObject("FPS Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(obj.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 82f;
            camera.nearClipPlane = 0.04f;
            camera.farClipPlane = 180f;
            camera.backgroundColor = new Color(0.08f, 0.13f, 0.18f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            motor.View = camera;
            FpsAudio audio = obj.AddComponent<FpsAudio>();
            FpsWeapon weapon = obj.AddComponent<FpsWeapon>();
            weapon.Motor = motor;
            weapon.Audio = audio;
            weapon.TracerMaterial = MaterialAsset("Tracer", Color.white, 0f, 0f, 0f, "Universal Render Pipeline/Particles/Unlit");
            Transform model = new GameObject("VX-30 / view model").transform;
            model.SetParent(cameraObject.transform, false);
            model.localPosition = new Vector3(0.29f, -0.29f, 0.5f);
            weapon.Model = model;
            Box("Receiver", model, Vector3.zero, new Vector3(0.12f, 0.14f, 0.38f), steel, false);
            Box("Handguard", model, new Vector3(0f, -0.005f, 0.26f), new Vector3(0.1f, 0.11f, 0.22f), dark, false);
            Box("Barrel", model, new Vector3(0f, 0.025f, 0.43f), new Vector3(0.035f, 0.035f, 0.18f), steel, false);
            Box("Magazine", model, new Vector3(0f, -0.14f, 0.06f), new Vector3(0.08f, 0.22f, 0.12f), dark, false).transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Box("Grip", model, new Vector3(0f, -0.14f, -0.11f), new Vector3(0.07f, 0.18f, 0.08f), dark, false);
            Box("Stock", model, new Vector3(0f, -0.02f, -0.28f), new Vector3(0.1f, 0.12f, 0.2f), dark, false);
            Box("Sight left", model, new Vector3(-0.025f, 0.11f, -0.015f), new Vector3(0.015f, 0.07f, 0.015f), dark, false);
            Box("Sight right", model, new Vector3(0.025f, 0.11f, -0.015f), new Vector3(0.015f, 0.07f, 0.015f), dark, false);
            Box("Sight reticle", model, new Vector3(0f, 0.1f, 0.22f), new Vector3(0.008f, 0.018f, 0.01f), cyan, false);
            Box("Receiver stripe", model, new Vector3(0.061f, 0f, 0.015f), new Vector3(0.006f, 0.028f, 0.24f), orange, false);
            Box("Left glove", model, new Vector3(-0.07f, -0.08f, 0.24f), new Vector3(0.09f, 0.09f, 0.15f), concrete, false);
            Box("Right glove", model, new Vector3(0.03f, -0.12f, -0.13f), new Vector3(0.09f, 0.12f, 0.1f), concrete, false);
            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(model, false);
            muzzle.localPosition = new Vector3(0f, 0.025f, 0.54f);
            weapon.Muzzle = muzzle;
            GameObject flash = Box("Muzzle flash", muzzle, Vector3.zero, new Vector3(0.075f, 0.075f, 0.12f), orange, false);
            flash.SetActive(false);
            weapon.MuzzleFlash = flash;
            return motor;
        }

        private static FpsEnemy BuildEnemyPrefab()
        {
            GameObject obj = new GameObject("Sentinel");
            FpsHealth health = obj.AddComponent<FpsHealth>();
            health.MaxHealth = 90f;
            CapsuleCollider collider = obj.AddComponent<CapsuleCollider>();
            collider.height = 1.85f;
            collider.radius = 0.36f;
            collider.center = new Vector3(0f, 0.925f, 0f);
            NavMeshAgent agent = obj.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.85f;
            agent.speed = 3.8f;
            agent.acceleration = 18f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 1f;
            agent.updateRotation = false;
            FpsEnemy enemy = obj.AddComponent<FpsEnemy>();
            enemy.IdleMaterial = orange;
            enemy.AlertMaterial = cyan;
            enemy.ProjectileMaterial = orange;
            Box("Torso", obj.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.6f, 0.65f, 0.38f), steel, false);
            Box("Armor", obj.transform, new Vector3(0f, 1.25f, 0.21f), new Vector3(0.43f, 0.35f, 0.1f), orange, false);
            Box("Helmet", obj.transform, new Vector3(0f, 1.7f, 0f), new Vector3(0.42f, 0.38f, 0.42f), dark, false);
            enemy.Visor = Box("Visor", obj.transform, new Vector3(0f, 1.73f, 0.22f), new Vector3(0.36f, 0.075f, 0.03f), orange, false).GetComponent<Renderer>();
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Leg", obj.transform, new Vector3(side * 0.17f, 0.42f, 0f), new Vector3(0.22f, 0.8f, 0.26f), dark, false);
                Box("Shoulder", obj.transform, new Vector3(side * 0.4f, 1.28f, 0f), new Vector3(0.22f, 0.32f, 0.3f), concrete, false);
                Box("Forearm", obj.transform, new Vector3(side * 0.34f, 1.05f, 0.25f), new Vector3(0.18f, 0.2f, 0.4f), steel, false);
            }
            Box("Enemy rifle", obj.transform, new Vector3(0.2f, 1.17f, 0.45f), new Vector3(0.13f, 0.13f, 0.65f), dark, false);
            Transform muzzle = new GameObject("Enemy muzzle").transform;
            muzzle.SetParent(obj.transform, false);
            muzzle.localPosition = new Vector3(0.2f, 1.17f, 0.83f);
            enemy.Muzzle = muzzle;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, Root + "/Prefabs/Sentinel.prefab");
            Object.DestroyImmediate(obj);
            return prefab.GetComponent<FpsEnemy>();
        }

        private static void BuildLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.41f, 0.49f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.008f;
            RenderSettings.fogColor = new Color(0.08f, 0.13f, 0.18f);
            GameObject sunObject = new GameObject("Key light");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;
            sun.color = new Color(1f, 0.83f, 0.65f);
            sun.shadows = LightShadows.Soft;
            sunObject.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.sun = sun;
            GameObject fillObject = new GameObject("Cool fill light");
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.85f;
            fill.color = new Color(0.6f, 0.8f, 1f);
            fill.shadows = LightShadows.None;
            fillObject.transform.rotation = Quaternion.Euler(35f, 145f, 0f);
            GameObject volumeObject = new GameObject("Atmosphere");
            Volume volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            string path = Root + "/Art/Atmosphere.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                Bloom bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(0.3f);
                bloom.threshold.Override(1.2f);
                Tonemapping tone = profile.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.ACES);
                AssetDatabase.CreateAsset(profile, path);
                foreach (VolumeComponent component in profile.components)
                {
                    AssetDatabase.AddObjectToAsset(component, profile);
                }
            }
            volume.sharedProfile = profile;
        }
    }
}
