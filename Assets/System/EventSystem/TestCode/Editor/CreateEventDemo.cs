using global::System;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Peter28.System.EventSystem
{
    public static class CreateEventDemo
    {
        public const string ScenePath = "Assets/System/EventSystem/TestCode/EventSystemDemo.unity";

        [MenuItem("Tools/Event System/Play Typed Demo")]
        public static void Play()
        {
            Main();
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/Event System/Clear Demo Play Override")]
        public static void ClearPlayOverride()
        {
            EditorSceneManager.playModeStartScene = null;
        }

        public static string Main()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Stop Play mode first.");
            }

            SceneAsset scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (scene == null)
            {
                throw new InvalidOperationException("Missing typed event demo: " + ScenePath);
            }

            EditorSceneManager.playModeStartScene = scene;
            return "Typed demo selected.";
        }
    }
}
