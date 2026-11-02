using global::System;
using global::System.IO;
using UnityEngine;

namespace Peter28.System.CinematicSystem
{
    public static class CinematicStorage
    {
        public static void Save(CinematicSequence sequence, string path)
        {
            if (!sequence.TryValidate(out string error))
            {
                throw new InvalidOperationException(error);
            }
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(directory);
            File.WriteAllText(path, JsonUtility.ToJson(sequence, true));
        }

        public static void Load(CinematicSequence destination, string path)
        {
            CinematicSequence candidate = ScriptableObject.CreateInstance<CinematicSequence>();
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
