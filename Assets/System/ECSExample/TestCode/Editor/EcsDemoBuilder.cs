using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Peter28.System.ECSExample
{
    public static class EcsDemoBuilder
    {
        public const string ScenePath = "Assets/System/ECSExample/TestCode/EcsExample.unity";

        [MenuItem("Tools/ECS Example/Create Demo Scene")]
        public static void CreateScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("请先退出 Play Mode 再生成 ECS 演示场景。");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene();
            EditorSceneManager.OpenScene(ScenePath);
        }

        // 不保存或覆盖项目已有场景；只生成本系统的测试场景。
        public static void BuildAndVerify()
        {
            BuildScene();
            EcsExampleVerification.Verify();
            EcsPackageInstaller.Install();
        }

        private static void BuildScene()
        {
            Scene previousScene = SceneManager.GetActiveScene();
            bool preservePrevious = !string.IsNullOrEmpty(previousScene.path);
            NewSceneMode mode = preservePrevious ? NewSceneMode.Additive : NewSceneMode.Single;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
            GameObject demo = new GameObject("ECS Example");
            demo.AddComponent<EcsExampleDemo>();
            GameObject cameraObject = new GameObject("Main Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.06f, 0.08f, 0.12f);
            cameraObject.tag = "MainCamera";
            cameraObject.AddComponent<AudioListener>();

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new global::System.InvalidOperationException("ECS 演示场景保存失败。");
            }

            if (preservePrevious)
            {
                EditorSceneManager.CloseScene(scene, true);
                SceneManager.SetActiveScene(previousScene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[ECSExample] Demo scene saved: {ScenePath}");
        }
    }
}
