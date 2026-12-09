using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class FishingVfxBuilder
    {
        public static void Install(FishingGame game)
        {
            if (EditorApplication.isPlaying)
            {
                throw new global::System.InvalidOperationException("请退出 Play Mode 后安装特效。");
            }
            FishingVfx vfx = game.World.GetComponent<FishingVfx>();
            if (vfx == null)
            {
                vfx = game.World.gameObject.AddComponent<FishingVfx>();
            }
            vfx.BubbleMaterial = MaterialFor("BubbleVfx", 0f);
            vfx.SparkMaterial = MaterialFor("SparkVfx", 1f);
            vfx.RingMaterial = game.World.PlayerHook.RadiusRing.sharedMaterial;
            game.Vfx = vfx;
            EditorUtility.SetDirty(vfx);
            EditorUtility.SetDirty(game);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        }

        private static Material MaterialFor(string name, float shape)
        {
            string path = FishingCartoonArt.Root + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Peter28/Fishing/Cartoon VFX");
                if (shader == null)
                {
                    throw new global::System.InvalidOperationException("未找到卡通特效 Shader。");
                }
                material = new Material(shader);
                material.SetFloat("_Shape", shape);
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }
    }
}
