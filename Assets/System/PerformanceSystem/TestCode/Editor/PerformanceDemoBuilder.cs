using Peter28.System.CameraSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Peter28.System.PerformanceSystem
{
    public static class PerformanceDemoBuilder
    {
        public const string Root = "Assets/System/PerformanceSystem/TestCode";
        public const string ScenePath = Root + "/PerformanceDemo.unity";

        [MenuItem("Peter28/Performance/Create Demo")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                return;
            }
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                GameObject cameraObject = new GameObject("Performance Camera", typeof(Camera), typeof(AudioListener), typeof(CameraDirector));
                cameraObject.tag = "MainCamera";
                cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 4f, -12f), Quaternion.Euler(25f, 0f, 0f));
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.035f, 0.055f, 0.085f);
                GameObject light = new GameObject("Key Light", typeof(Light));
                light.GetComponent<Light>().type = LightType.Directional;
                light.GetComponent<Light>().intensity = 2f;
                light.transform.rotation = Quaternion.Euler(45f, -25f, 0f);
                CreatePrimitive("Stage", PrimitiveType.Cube, new Vector3(0f, -0.3f, 0f), new Vector3(18f, 0.5f, 12f), "Stage");
                Transform guide = CreatePrimitive("Guide", PrimitiveType.Capsule, new Vector3(2f, 1f, 0f), Vector3.one, "Visual").transform;
                Transform player = CreatePrimitive("Partner", PrimitiveType.Capsule, new Vector3(-2f, 1f, 0f), Vector3.one, "Player-WASD").transform;
                PerformanceSequence sequence = ScriptableObject.CreateInstance<PerformanceSequence>();
                sequence.Duration = 8f;
                PoseTrack guideTrack = new PoseTrack
                {
                    BindingId = "guide"
                };
                AddKey(guideTrack, 0f, guide.position, Vector3.zero);
                AddKey(guideTrack, 2f, new Vector3(0f, 1f, 0f), new Vector3(0f, 90f, 0f));
                AddKey(guideTrack, 5f, new Vector3(-1f, 1f, 2f), new Vector3(0f, 180f, 0f));
                AddKey(guideTrack, 8f, new Vector3(2f, 1f, 0f), Vector3.zero);
                sequence.Tracks.Add(guideTrack);
                PoseTrack partnerTrack = new PoseTrack
                {
                    BindingId = "partner",
                    SmoothInterpolation = true
                };
                AddKey(partnerTrack, 0f, player.position, Vector3.zero);
                AddKey(partnerTrack, 4f, new Vector3(-3f, 1f, 2f), new Vector3(0f, -90f, 0f));
                AddKey(partnerTrack, 8f, player.position, Vector3.zero);
                sequence.Tracks.Add(partnerTrack);
                PoseTrack cameraTrack = new PoseTrack
                {
                    BindingId = "camera",
                    SmoothInterpolation = true
                };
                AddKey(cameraTrack, 0f, cameraObject.transform.position, cameraObject.transform.eulerAngles);
                AddKey(cameraTrack, 4f, new Vector3(-3f, 4f, -9f), new Vector3(25f, 18f, -2f));
                AddKey(cameraTrack, 8f, cameraObject.transform.position, cameraObject.transform.eulerAngles);
                sequence.Tracks.Add(cameraTrack);
                AssetDatabase.CreateAsset(sequence, Root + "/DemoSequence.asset");
                PerformanceDirector director = new GameObject("Performance Director", typeof(PerformanceDirector)).GetComponent<PerformanceDirector>();
                director.Sequence = sequence;
                Bind(director, "guide", guide);
                Bind(director, "partner", player);
                Bind(director, "camera", cameraObject.transform);
                director.SuspendDuringPreview = new Behaviour[]
                {
                    cameraObject.GetComponent<CameraDirector>()
                };
                GameObject ui = new GameObject("Runtime Performance Editor");
                ui.SetActive(false);
                UIDocument document = ui.AddComponent<UIDocument>();
                PanelSettings settings = ScriptableObject.CreateInstance<PanelSettings>();
                settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                settings.referenceResolution = new Vector2Int(1600, 1000);
                settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                settings.match = 0.5f;
                settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/System/PerformanceSystem/Runtime/UI/PerformanceTheme.tss");
                settings.textSettings = CreateTextSettings();
                AssetDatabase.CreateAsset(settings, Root + "/PerformancePanel.asset");
                document.panelSettings = settings;
                PerformanceRuntimeEditor runtime = ui.AddComponent<PerformanceRuntimeEditor>();
                runtime.Director = director;
                runtime.Stylesheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(PerformanceEditorWindow.StylePath);
                ui.SetActive(true);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static PanelTextSettings CreateTextSettings()
        {
            Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/SwarmDemo/Art/DemoChinese.ttf");
            FontAsset font = FontAsset.CreateFontAsset(source);
            font.name = "Performance Chinese";
            AssetDatabase.CreateAsset(font, Root + "/PerformanceChinese.asset");
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (Texture2D texture in font.atlasTextures)
            {
                AssetDatabase.AddObjectToAsset(texture, font);
            }
            PanelTextSettings settings = ScriptableObject.CreateInstance<PanelTextSettings>();
            settings.fallbackFontAssets = new global::System.Collections.Generic.List<FontAsset>
            {
                font
            };
            AssetDatabase.CreateAsset(settings, Root + "/PerformanceTextSettings.asset");
            return settings;
        }

        private static void Bind(PerformanceDirector director, string id, Transform target)
        {
            director.Bindings.Add(new PerformanceBinding
            {
                Id = id,
                Target = target
            });
        }

        private static void AddKey(PoseTrack track, float time, Vector3 position, Vector3 rotation)
        {
            track.Keys.Add(new PoseKeyframe
            {
                Time = time,
                Position = position,
                EulerAngles = rotation
            });
        }

        private static GameObject CreatePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, string material)
        {
            GameObject item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.position = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/System/DialogueSystem/TestCode/" + material + ".mat");
            return item;
        }
    }
}
