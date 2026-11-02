using global::System;
using Peter28.System.JsonStorageSystem;

namespace Peter28.System.TalentTreeSystem
{
    public static class TalentTreeStorage
    {
        public static TalentTreeData ParseConfiguration(string json)
        {
            TalentTreeData data = JsonStorage.Deserialize<TalentTreeData>(json);
            if (!TalentTreeValidation.Validate(data, out string error))
            {
                throw new ArgumentException(error);
            }
            return data;
        }

        public static TalentTreeData ReadConfiguration(string path)
        {
            TalentTreeData data = JsonStorage.Read<TalentTreeData>(path);
            if (!TalentTreeValidation.Validate(data, out string error))
            {
                throw new ArgumentException(error);
            }
            return data;
        }

        public static void WriteConfiguration(string path, TalentTreeData data)
        {
            if (!TalentTreeValidation.Validate(data, out string error))
            {
                throw new ArgumentException(error);
            }
            JsonStorage.Write(path, data);
        }

        public static void SaveProgress(string path, TalentTreeSession session)
        {
            JsonStorage.Write(path, session.CaptureState());
        }

        public static bool LoadProgress(string path, TalentTreeSession session, out string error)
        {
            if (!JsonStorage.TryRead(path, out TalentTreeState saved, out error))
            {
                return false;
            }
            return session.RestoreState(saved, out error);
        }
    }
}
