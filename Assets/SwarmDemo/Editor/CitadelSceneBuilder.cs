using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SwarmDemo.Editor
{
    public static class CitadelSceneBuilder
    {
        [MenuItem("Tools/Swarm Demo/Apply Citadel Prototype")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new System.InvalidOperationException("Apply the citadel prototype in Edit mode.");
            }
            StageUtility.GoToMainStage();
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/SwarmDemo/Scenes/FissionDemo.unity")
            {
                throw new System.InvalidOperationException("Open FissionDemo before applying the citadel prototype.");
            }
            var game = Object.FindAnyObjectByType<DemoGame>();
            CitadelActorsBuilder.Apply();
            CitadelHudBuilder.Apply();
            if (!game.battlefield)
            {
                var world = (GameObject)PrefabUtility.InstantiatePrefab(CitadelWorldBuilder.Build(), scene);
                game.battlefield = world.GetComponent<BattlefieldLayout>();
                game.townVisit = world.GetComponent<TownVisitController>();
                foreach (var old in scene.GetRootGameObjects().Where(item => item.name.StartsWith("Arena ·")))
                {
                    old.SetActive(false);
                }
            }
            game.arenaCamera.backgroundColor = new Color(.12f, .15f, .12f);
            game.arenaCamera.transform.position = new Vector3(0, 0, -10);
            game.arenaCamera.orthographicSize = 10;
            foreach (var upgrade in game.upgrades)
            {
                upgrade.accent = new Color(.84f, .68f, .35f);
                upgrade.description = upgrade.description.Replace("子弹", "弩矢").Replace("分裂弹", "分裂箭").Replace("追击弹", "追击箭");
                EditorUtility.SetDirty(upgrade);
            }
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
    }
}
