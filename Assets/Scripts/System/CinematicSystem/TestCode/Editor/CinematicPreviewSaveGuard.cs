using UnityEditor;
using UnityEngine;

namespace Peter28.System.CinematicSystem
{
    public sealed class CinematicPreviewSaveGuard : AssetModificationProcessor
    {
        private static string[] OnWillSaveAssets(string[] paths)
        {
            foreach (string path in paths)
            {
                if (!path.EndsWith(".unity", global::System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                foreach (CinematicDirector director in Object.FindObjectsByType<CinematicDirector>(FindObjectsInactive.Include))
                {
                    director.EndPreview();
                }
                break;
            }
            return paths;
        }
    }
}
