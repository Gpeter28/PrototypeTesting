using global::System;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Peter28.System.EventSystem
{
    public static class CreateEventDemoDeparted
    {
        public const string ScenePath = "Assets/System/EventSystem/departed/TestCode/EventSystemDemoDeparted.unity";

        [MenuItem("Tools/Event System/Play Departed Demo")]
        public static void Play()
        {
            Main();
            EditorApplication.isPlaying = true;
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
                throw new InvalidOperationException("Missing direct argument demo: " + ScenePath);
            }

            EditorSceneManager.playModeStartScene = scene;
            return "Departed direct argument demo selected.";
        }
    }
}
