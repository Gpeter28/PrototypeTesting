using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SwarmDemo.Editor
{
    public static class DemoSceneBuilder
    {
        [MenuItem("Tools/Swarm Demo/Create or Open Demo")]
        public static void Build()
        {
            const string scenePath = "Assets/SwarmDemo/Scenes/FissionDemo.unity";
            if (File.Exists(scenePath))
            {
                DemoProjectileAssets.Ensure();
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(scenePath);
                }

                return;
            }

            Directory.CreateDirectory("Assets/SwarmDemo/Art");
            Directory.CreateDirectory("Assets/SwarmDemo/Data");
            Directory.CreateDirectory("Assets/SwarmDemo/Scenes");
            AssetDatabase.Refresh();
            var square = MakeSprite("Square", 0);
            var disc = MakeSprite("Disc", 1);
            var ring = MakeSprite("Ring", 2);
            var diamond = MakeSprite("Diamond", 3);
            var weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            AssetDatabase.CreateAsset(weapon, "Assets/SwarmDemo/Data/StarterWeapon.asset");
            DemoProjectileAssets.Ensure();
            // Additive creation preserves any unrelated open scene and its in-memory work.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var cameraObject = new GameObject("Arena Camera");
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            camera.orthographicSize = 10;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.018f, .035f, .05f);
            cameraObject.AddComponent<AudioListener>();
            var arena = new GameObject("Arena · 60 x 60");
            DemoVisuals.Arena(arena.transform, square, ring);
            var root = new GameObject("Fission Demo");
            var game = root.AddComponent<DemoGame>();
            game.weaponDefinition = weapon;
            game.square = square;
            game.disc = disc;
            game.ring = ring;
            game.diamond = diamond;
            game.arenaCamera = camera;
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            // Put the demo first while retaining the existing build scene entries.
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
            foreach (var entry in EditorBuildSettings.scenes)
            {
                if (entry.path != scenePath)
                {
                    scenes.Add(entry);
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static Sprite MakeSprite(string name, int shape)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + .5f - size * .5f) / (size * .5f), dy = (y + .5f - size * .5f) / (size * .5f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = shape == 0 ? 1 : shape == 1 ? Mathf.Clamp01((1 - r) * 32) : shape == 2 ? Mathf.Clamp01((1 - r) * 32) * Mathf.Clamp01((r - .86f) * 32) : Mathf.Clamp01((1 - Mathf.Abs(dx) - Mathf.Abs(dy)) * 32);
                    texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
            }

            texture.Apply();
            string path = "Assets/SwarmDemo/Art/" + name + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = size;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
