using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using TMPro;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class FishingDemoBuilder
    {
        public const string Root = "Assets/Scripts/Games/Prototype/FishingDemo/TestCode";
        public const string ScenePath = Root + "/FishingDemo.unity";

        [MenuItem("Tools/Peter28/Fishing/Create or rebuild demo")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                throw new global::System.InvalidOperationException("请先退出 Play Mode 再创建钓鱼场景。");
            }
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            {
                throw new global::System.InvalidOperationException("当前场景有未保存改动，请先保存。");
            }
            global::System.IO.Directory.CreateDirectory(Root + "/Data");
            AssetDatabase.Refresh();
            FishingArtBuilder.Build();
            FishingBalance balance = BuildBalance();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = new GameObject("Orthographic fishing camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 9f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = FishingArtBuilder.ColorOf("082C43");
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.allowHDR = false;
            FishingWorldView world = FishingWorldBuilder.Build(camera);
            string fontPath = Root + "/Art/FishingChinese SDF.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath) == null)
            {
                AssetDatabase.CopyAsset("Assets/SwarmDemo/Art/DemoChinese SDF.asset", fontPath);
            }
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (font == null)
            {
                throw new global::System.InvalidOperationException("未找到项目已有中文 TMP 字体。");
            }
            FishingHud hud = FishingHudBuilder.Build(font);
            GameObject events = new GameObject("Fishing UI EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            FishingGame game = new GameObject("Fishing game", typeof(FishingGame), typeof(FishingSound)).GetComponent<FishingGame>();
            game.Balance = balance;
            game.World = world;
            game.Hud = hud;
            game.Sound = game.GetComponent<FishingSound>();
            FishingUpgradeDemoBuilder.Install(game);
            FishingCartoonArt.Apply(game);
            FishingVfxBuilder.Install(game);
            FishingTownBuilder.Install(game);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = game.gameObject;
            Debug.Log("Fishing demo ready: " + ScenePath);
        }

        [MenuItem("Tools/Peter28/Fishing/Open demo")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        private static FishingBalance BuildBalance()
        {
            string[] names = new string[]
            {
                "银鳞鱼", "珊瑚鲷", "青背鲈", "金纹鲷", "紫鳍鱼", "月光鱼"
            };
            string[] colors = new string[]
            {
                "A8DAD0", "EDAA8B", "6BBCAA", "F1D077", "AFACC9", "83C9D5"
            };
            int[] values = new int[]
            {
                8, 12, 18, 25, 36, 50
            };
            FishingBalance balance = AssetDatabase.LoadAssetAtPath<FishingBalance>(Root + "/Data/FishingBalance.asset");
            if (balance == null)
            {
                balance = ScriptableObject.CreateInstance<FishingBalance>();
                AssetDatabase.CreateAsset(balance, Root + "/Data/FishingBalance.asset");
            }
            balance.Species = new FishSpecies[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = Root + "/Data/Fish" + i + ".asset";
                FishSpecies species = AssetDatabase.LoadAssetAtPath<FishSpecies>(path);
                if (species == null)
                {
                    species = ScriptableObject.CreateInstance<FishSpecies>();
                    species.DisplayName = names[i];
                    species.Value = values[i];
                    species.BiteEnergy = 6f + i * 1.7f;
                    species.CatchSeconds = 0.85f + i * 0.24f;
                    species.SwimSpeed = 0.65f + i * 0.12f;
                    species.MinimumDepth = 0.8f + i * 1.4f;
                    species.MaximumDepth = Mathf.Min(12f, 4.5f + i * 1.7f);
                    species.Size = 0.7f + i * 0.055f;
                    species.Tint = FishingArtBuilder.ColorOf(colors[i]);
                    AssetDatabase.CreateAsset(species, path);
                }
                species.Sprite = FishingArtBuilder.Fish("Fish" + i, species.Tint, i);
                species.Material = FishingArtBuilder.MaterialFor(species.Sprite);
                balance.Species[i] = species;
                EditorUtility.SetDirty(species);
            }
            EditorUtility.SetDirty(balance);
            return balance;
        }
    }
}
