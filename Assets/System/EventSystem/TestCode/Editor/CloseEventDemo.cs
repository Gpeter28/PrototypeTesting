using global::System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Peter28.System.EventSystem
{
    public static class CloseEventDemo
    {
        public static string Main()
        {
            if (EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("Stop Play mode first.");
            }

            const string path = "Assets/System/EventSystem/TestCode/EventSystemDemo.unity";
            Scene scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isDirty)
            {
                throw new InvalidOperationException("Save your demo scene edits before closing it.");
            }

            EditorSceneManager.playModeStartScene = null;
            if (scene.IsValid() && SceneManager.sceneCount > 1)
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            return "Demo Play override cleared. Original scenes preserved.";
        }
    }
}
