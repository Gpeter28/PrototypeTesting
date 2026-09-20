using global::System;
using global::System.IO;
using UnityEngine;

namespace Peter28.System.PerformanceSystem
{
    public static class PerformanceStorage
    {
        public static void Save(PerformanceSequence sequence, string path)
        {
            if (!sequence.TryValidate(out string error))
            {
                throw new InvalidOperationException(error);
            }
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(directory);
            File.WriteAllText(path, JsonUtility.ToJson(sequence, true));
        }

        public static void Load(PerformanceSequence destination, string path)
        {
            PerformanceSequence candidate = ScriptableObject.CreateInstance<PerformanceSequence>();
            try
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(path), candidate);
                if (!candidate.TryValidate(out string error))
                {
                    throw new InvalidOperationException(error);
                }
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(candidate), destination);
            }
            finally
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(candidate);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(candidate);
                }
            }
        }
    }
}
