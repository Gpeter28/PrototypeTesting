using System;
using GameEvents.Demo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CreateEventDemo
{
    public static string Main()
    {
        if (EditorApplication.isPlaying)
        {
            throw new InvalidOperationException("Stop Play mode before creating the scene.");
        }

        const string path = "Assets/GameEvents/Demo/EventBusDemo.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
        {
            throw new InvalidOperationException("Demo scene already exists; open it instead.");
        }

        // Keep existing scenes and their unsaved edits loaded.
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        GameObject root = new GameObject("Event Bus Demo");
        root.AddComponent<EventDemoHud>();
        root.AddComponent<EventBusDemo>();
        GameObject cameraObject = new GameObject("Demo Camera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.035f, 0.055f, 0.08f);
        cameraObject.transform.position = new Vector3(0, 0, -10);
        EditorSceneManager.SaveScene(scene, path);
        // Solo play this scene without unloading or saving the user's other scenes.
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        Selection.activeGameObject = root;
        return "Created " + path + "; playModeStartScene set to demo; other scenes preserved.";
    }
}
