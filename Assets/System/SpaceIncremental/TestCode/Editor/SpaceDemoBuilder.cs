using global::System;
using global::System.Collections.Generic;
using global::System.IO;
using Peter28.System.UpgradeTreeSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Peter28.System.SpaceIncremental
{
    public static class SpaceDemoBuilder
    {
        public const string Root = "Assets/System/SpaceIncremental/TestCode";
        public const string ScenePath = Root + "/SpaceIncremental.unity";

        [MenuItem("Tools/Peter28/Space Incremental/Create demo")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Stop Play Mode before generating this scene.");
            }
            Directory.CreateDirectory(Root + "/Data");
            Directory.CreateDirectory(Root + "/Art");
            AssetDatabase.Refresh();
            SpaceBalance balance = Asset<SpaceBalance>(Root + "/Data/SpaceBalance.asset");
            UpgradeTreeAsset tree = UpgradeTree();
            Mesh ship = ShipMesh();
            Mesh quad = QuadMesh();
            Mesh ring = RingMesh();
            Material player = Material("Player", new Color(0.84f, 0.96f, 0.92f));
            Material scout = Material("Scout", new Color(0.92f, 0.36f, 0.27f));
            Material interceptor = Material("Interceptor", new Color(0.73f, 0.54f, 0.88f));
            Material heavy = Material("Heavy", new Color(0.98f, 0.66f, 0.26f));
            Material bullet = Material("Projectile", new Color(0.35f, 0.95f, 0.83f));
            Material star = Material("Stars", new Color(0.24f, 0.36f, 0.42f));
            Material grid = Material("Navigation grid", new Color(0.055f, 0.10f, 0.135f));
            Material health = Material("Health", new Color(0.94f, 0.55f, 0.29f));
            PanelSettings panel = Asset<PanelSettings>(Root + "/SpacePanel.asset");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1440, 900);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "/SpaceTheme.tss");
            EditorUtility.SetDirty(panel);

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                Camera camera = new GameObject("Space camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                camera.tag = "MainCamera";
                camera.transform.position = new Vector3(7f, 0f, -50f);
                camera.orthographic = true;
                camera.orthographicSize = 28f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 100f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.021f, 0.039f, 0.065f);

                SpaceGame game = new GameObject("Space Incremental Session", typeof(SpaceGame)).GetComponent<SpaceGame>();
                game.Balance = balance;
                game.UpgradeTree = tree;
                SpaceFleetRenderer fleet = new GameObject("Batched fleet renderer", typeof(SpaceFleetRenderer)).GetComponent<SpaceFleetRenderer>();
                fleet.Game = game;
                fleet.ShipMesh = ship;
                fleet.QuadMesh = quad;
                fleet.RingMesh = ring;
                fleet.PlayerMaterial = player;
                fleet.EnemyMaterials = new[]
                {
                    scout,
                    interceptor,
                    heavy
                };
                fleet.BulletMaterial = bullet;
                fleet.StarMaterial = star;
                fleet.GridMaterial = grid;
                fleet.HealthMaterial = health;
                game.Fleet = fleet;
                UIDocument document = new GameObject("Shipyard HUD", typeof(UIDocument), typeof(SpaceHud)).GetComponent<UIDocument>();
                document.panelSettings = panel;
                document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "/SpaceHud.uxml");
                document.GetComponent<SpaceHud>().Game = game;
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                {
                    throw new IOException("Could not save the SpaceIncremental scene.");
                }
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[SpaceIncremental] Generated " + ScenePath + "; existing configuration assets were preserved.");
        }

        [MenuItem("Tools/Peter28/Space Incremental/Open demo")]
        public static void Open()
        {
            foreach (Scene scene in EnumerableScenes())
            {
                if (scene.isDirty)
                {
                    throw new InvalidOperationException("Save the modified scene before opening the space demo.");
                }
            }
            EditorSceneManager.OpenScene(ScenePath);
        }

        private static IEnumerable<Scene> EnumerableScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                yield return SceneManager.GetSceneAt(i);
            }
        }

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }
            T value = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(value, path);
            return value;
        }

        private static UpgradeTreeAsset UpgradeTree()
        {
            string path = Root + "/Data/SpaceUpgradeTree.asset";
            UpgradeTreeAsset existing = AssetDatabase.LoadAssetAtPath<UpgradeTreeAsset>(path);
            if (existing != null)
            {
                return existing;
            }
            UpgradeTreeAsset tree = ScriptableObject.CreateInstance<UpgradeTreeAsset>();
            tree.Title = "打捞战机改装";
            tree.RootId = "space.hull.core";
            tree.Nodes.Add(new UpgradeNode
            {
                Id = tree.RootId,
                Title = "打捞执照",
                Description = "基础战机与自动回收协议",
                StartsUnlocked = true,
                MaxLevel = 1
            });
            AddNode(tree, "space.weapon.damage", "磁轨炮", "伤害 +4", "damage", 24, 12, new Vector2(-240f, -160f));
            AddNode(tree, "space.weapon.cycle", "循环加速", "射速系数 +15%", "fireRate", 30, 10, new Vector2(0f, -240f));
            AddNode(tree, "space.cargo", "扩展货舱", "打捞容量 +8", "cargo", 32, 12, new Vector2(240f, -160f));
            AddNode(tree, "space.fuel", "燃料储备", "出航时间 +10 秒", "fuel", 38, 10, new Vector2(240f, 100f));
            AddNode(tree, "space.armor", "船体加固", "船体上限 +20", "hull", 30, 10, new Vector2(0f, 240f));
            AddNode(tree, "space.salvage", "精密回收", "残骸价值 +15%", "salvage", 44, 10, new Vector2(-240f, 100f));
            UpgradeNode drones = AddNode(tree, "space.drones", "自动僚机", "增加一架自动攻击僚机", "drones", 90, 3, new Vector2(-450f, -160f));
            drones.Prerequisites.Clear();
            drones.Prerequisites.Add(new UpgradePrerequisite
            {
                NodeId = "space.weapon.damage",
                Level = 2
            });
            drones.Conditions.Add(new UpgradeCondition
            {
                Kind = UpgradeConditionKind.Counter,
                Key = "completed_runs",
                Amount = 2,
                Label = "完成两次出航"
            });
            List<string> errors = UpgradeTreeValidation.Validate(tree);
            if (errors.Count > 0)
            {
                throw new InvalidOperationException(string.Join("\n", errors));
            }
            AssetDatabase.CreateAsset(tree, path);
            return tree;
        }

        private static UpgradeNode AddNode(UpgradeTreeAsset tree, string id, string title, string description,
            string stat, int cost, int maxLevel, Vector2 position)
        {
            UpgradeNode node = new UpgradeNode();
            node.Id = id;
            node.Title = title;
            node.Description = description;
            node.Cost = cost;
            node.CostGrowth = 1.55f;
            node.MaxLevel = maxLevel;
            node.Position = position;
            node.Prerequisites.Add(new UpgradePrerequisite
            {
                NodeId = tree.RootId,
                Level = 1
            });
            node.Effects.Add(new UpgradeEffect
            {
                Stat = stat,
                Amount = 1f
            });
            tree.Nodes.Add(node);
            return node;
        }

        private static Material Material(string name, Color color)
        {
            string path = Root + "/Art/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/SpaceInstanced.shader");
            if (shader == null)
            {
                throw new InvalidOperationException("Instanced shader has not imported.");
            }
            Material material = new Material(shader);
            material.name = name;
            material.SetColor("_BaseColor", color);
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Mesh ShipMesh()
        {
            string path = Root + "/Art/Salvage fighter.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                return existing;
            }
            Mesh mesh = new Mesh();
            mesh.name = "Original salvage fighter";
            mesh.vertices = new[]
            {
                new Vector3(0f, 0.8f, 0f),
                new Vector3(-0.2f, 0.15f, 0f),
                new Vector3(-0.6f, -0.35f, 0f),
                new Vector3(-0.55f, -0.55f, 0f),
                new Vector3(-0.15f, -0.35f, 0f),
                new Vector3(0f, -0.55f, 0f),
                new Vector3(0.15f, -0.35f, 0f),
                new Vector3(0.55f, -0.55f, 0f),
                new Vector3(0.6f, -0.35f, 0f),
                new Vector3(0.2f, 0.15f, 0f),
                new Vector3(0f, 0f, -0.1f)
            };
            int[] triangles = new int[30];
            for (int i = 0; i < 10; i++)
            {
                triangles[i * 3] = 10;
                triangles[i * 3 + 1] = i;
                triangles[i * 3 + 2] = (i + 1) % 10;
            }
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh QuadMesh()
        {
            string path = Root + "/Art/Quad.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                return existing;
            }
            Mesh mesh = new Mesh();
            mesh.name = "Batch quad";
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f)
            };
            mesh.triangles = new[]
            {
                0, 1, 2,
                0, 2, 3
            };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Mesh RingMesh()
        {
            string path = Root + "/Art/Boundary.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                return existing;
            }
            const int segments = 128;
            Vector3[] vertices = new Vector3[segments * 2];
            int[] triangles = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 2f);
                vertices[i * 2] = new Vector3(direction.x, direction.y, 0f);
                vertices[i * 2 + 1] = new Vector3(direction.x * 0.997f, direction.y * 0.997f, 0f);
                int next = (i + 1) % segments;
                triangles[i * 6] = i * 2;
                triangles[i * 6 + 1] = next * 2;
                triangles[i * 6 + 2] = i * 2 + 1;
                triangles[i * 6 + 3] = next * 2;
                triangles[i * 6 + 4] = next * 2 + 1;
                triangles[i * 6 + 5] = i * 2 + 1;
            }
            Mesh mesh = new Mesh();
            mesh.name = "Navigation boundary";
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
