using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class DemoPrefabMigration
    {
        [MenuItem("Tools/Swarm Demo/Create Prefabs and Upgrade Assets")]
        public static void Migrate()
        {
            if (EditorApplication.isPlaying)
            {
                throw new global::System.InvalidOperationException("Exit Play mode before migrating.");
            }
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/FissionDemo.unity")
            {
                throw new global::System.InvalidOperationException("Open FissionDemo.unity before migrating.");
            }
            Directory.CreateDirectory(PrefabAuthoring.Folder);
            Directory.CreateDirectory("Assets/SwarmDemo/Data/Upgrades");
            AssetDatabase.Refresh();
            var game = Object.FindAnyObjectByType<DemoGame>();
            if (!game)
            {
                throw new global::System.InvalidOperationException("DemoGame is missing.");
            }
            Undo.RecordObject(game, "Migrate demo prefab references");
            if (!game.playerPrefab)
            {
                game.playerPrefab = PrefabAuthoring.Player().GetComponent<PlayerController>();
            }
            if (game.enemyPrefabs == null || game.enemyPrefabs.Length == 0)
            {
                game.enemyPrefabs = new EnemyAgent[3];
                for (int i = 0; i < game.enemyPrefabs.Length; i++)
                {
                    game.enemyPrefabs[i] = PrefabAuthoring.Enemy(i).GetComponent<EnemyAgent>();
                }
            }
            if (!game.projectilePrefab)
            {
                game.projectilePrefab = PrefabAuthoring.Projectile().GetComponent<Projectile>();
            }
            if (!game.experiencePrefab)
            {
                game.experiencePrefab = PrefabAuthoring.Experience().GetComponent<ExperienceOrb>();
            }
            if (!game.impactPrefab)
            {
                game.impactPrefab = PrefabAuthoring.Impact().GetComponent<ImpactPulse>();
            }
            if (!game.hud)
            {
                var hudPrefab = PrefabAuthoring.Load("Hud");
                if (!hudPrefab)
                {
                    throw new global::System.InvalidOperationException("Missing Assets/SwarmDemo/Prefabs/Hud.prefab. Restore the saved HUD prefab before migrating.");
                }
                var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
                Undo.RegisterCreatedObjectUndo(hud, "Create prefab HUD");
                game.hud = hud.GetComponent<DemoHud>();
            }
            if (!game.actorRoot)
            {
                game.actorRoot = Container("Runtime actors", game.transform);
            }
            if (!game.projectileRoot)
            {
                game.projectileRoot = Container("Projectile pool", game.transform);
            }
            if (!game.GetComponent<AudioSource>())
            {
                var audio = Undo.AddComponent<AudioSource>(game.gameObject);
                audio.playOnAwake = false;
            }
            if (game.upgrades == null || game.upgrades.Length == 0)
            {
                game.upgrades = DemoUpgradeAssets.Ensure();
            }
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Arena · 60 x 60" && !PrefabUtility.IsPartOfPrefabInstance(root))
                {
                    PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabAuthoring.Folder + "Arena.prefab", InteractionMode.AutomatedAction);
                }
            }
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static Transform Container(string name, Transform parent)
        {
            var root = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(root, "Create runtime container");
            root.transform.SetParent(parent, false);
            return root.transform;
        }
    }
}
