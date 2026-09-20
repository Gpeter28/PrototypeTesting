using UnityEditor;
using UnityEngine;

namespace Peter28.System.PerformanceSystem
{
    public sealed class PerformancePreviewSaveGuard : AssetModificationProcessor
    {
        private static string[] OnWillSaveAssets(string[] paths)
        {
            foreach (string path in paths)
            {
                if (!path.EndsWith(".unity", global::System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                foreach (PerformanceDirector director in Object.FindObjectsByType<PerformanceDirector>(FindObjectsInactive.Include))
                {
                    director.EndPreview();
                }
                break;
            }
            return paths;
        }
    }
}
