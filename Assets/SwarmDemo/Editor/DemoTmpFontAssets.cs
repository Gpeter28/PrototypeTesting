using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace SwarmDemo.Editor
{
    public static class DemoTmpFontAssets
    {
        public const string Path = "Assets/SwarmDemo/Art/DemoChinese SDF.asset";

        public static TMP_FontAsset Ensure()
        {
            if (!Resources.Load<TMP_Settings>("TMP Settings")
                || !Shader.Find("TextMeshPro/Mobile/Distance Field"))
            {
                throw new System.InvalidOperationException("Import TMP Essential Resources before creating the Chinese TMP font.");
            }

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Path);
            if (existing)
            {
                return existing;
            }

            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/SwarmDemo/Art/DemoChinese.ttf");
            if (!source)
            {
                throw new System.InvalidOperationException("Missing project Chinese font: DemoChinese.ttf");
            }

            var font = TMP_FontAsset.CreateFontAsset(source, 48, 5, GlyphRenderMode.SDFAA,
                2048, 2048, AtlasPopulationMode.Dynamic, true);
            font.name = "DemoChinese SDF";
            AssetDatabase.CreateAsset(font, Path);
            font.material.name = "DemoChinese SDF Material";
            AssetDatabase.AddObjectToAsset(font.material, font);

            var content = string.Concat(Directory.GetFiles("Assets/SwarmDemo", "*.cs", SearchOption.AllDirectories)
                .Select(File.ReadAllText));
            var characters = new string(content.Where(character => character >= ' ' && !char.IsControl(character))
                .Concat(Enumerable.Range(32, 95).Select(value => (char)value)).Distinct().ToArray());
            font.TryAddCharacters(characters, out string missing);
            if (!string.IsNullOrEmpty(missing))
            {
                Debug.LogWarning("Chinese TMP font cannot include these source characters: " + missing);
            }

            foreach (var texture in font.atlasTextures)
            {
                if (!AssetDatabase.Contains(texture))
                {
                    texture.name = "DemoChinese SDF Atlas";
                    AssetDatabase.AddObjectToAsset(texture, font);
                }
                EditorUtility.SetDirty(texture);
            }
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }
    }
}
