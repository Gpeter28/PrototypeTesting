using Peter28.System.SkillSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Peter28.System.DungeonPrototype
{
    public static class DungeonBuilder
    {
        private const string Root = "Assets/System/DungeonPrototype/TestCode/";
        public const string ScenePath = Root + "SunkenVault.unity";

        [MenuItem("Tools/Peter28/Dungeon Prototype/Create or Open")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()))
            {
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var run = new GameObject("Dungeon").AddComponent<DungeonRun>();
            run.Settings = LoadOrCreate(Root + "DungeonSettings.asset", ScriptableObject.CreateInstance<DungeonSettings>());
            run.Slash = CreateSkill("VaultSlash", 9, 3, 27f, 1.15f, new Vector3(0f, 0.8f, 1.18f));
            run.Pulse = CreateSkill("VaultPulse", 16, 5, 43f, 2.45f, Vector3.up * 0.75f);
            var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "Dungeon Palette.mat");
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, Root + "Dungeon Palette.mat");
            }
            run.PaletteMaterial = material;
            var cameraObject = new GameObject("Dungeon camera");
            run.View = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            run.View.orthographic = true;
            run.View.orthographicSize = 8f;
            run.View.clearFlags = CameraClearFlags.SolidColor;
            run.View.backgroundColor = new Color(0.04f, 0.06f, 0.08f);
            var lightObject = new GameObject("Directional light");
            lightObject.transform.rotation = Quaternion.Euler(54f, -30f, 0f);
            Light lamp = lightObject.AddComponent<Light>();
            lamp.type = LightType.Directional;
            lamp.intensity = 1.55f;
            lamp.shadows = LightShadows.Soft;
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        private static T LoadOrCreate<T>(string path, T data) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                Object.DestroyImmediate(data);
                return existing;
            }
            AssetDatabase.CreateAsset(data, path);
            return data;
        }

        private static SkillDefinition CreateSkill(string id, int length, int frame, float damage, float radius, Vector3 offset)
        {
            var skill = ScriptableObject.CreateInstance<SkillDefinition>();
            skill.DisplayName = id;
            skill.TotalFrames = length;
            skill.Hits.Add(new SkillHitFrame
            {
                Frame = frame,
                Damage = damage,
                Radius = radius,
                Offset = offset
            });
            return LoadOrCreate(Root + id + ".asset", skill);
        }
    }
}
