using global::System;
using global::System.IO;
using global::System.Text;
using UnityEngine;

namespace Peter28.System.JsonStorageSystem
{
    public static class JsonStorage
    {
        public static string Serialize<T>(T value, bool pretty = true)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            if (value is UnityEngine.Object)
            {
                throw new ArgumentException("请序列化纯数据对象，而不是 Unity 资源。", nameof(value));
            }
            return JsonUtility.ToJson(value, pretty);
        }

        public static T Deserialize<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("JSON 内容为空。");
            }
            T value = JsonUtility.FromJson<T>(json);
            if (value == null)
            {
                throw new InvalidDataException("JSON 无法转换为目标数据类型。");
            }
            return value;
        }

        public static T Read<T>(string path) where T : class
        {
            return Deserialize<T>(File.ReadAllText(path, Encoding.UTF8));
        }

        public static bool TryRead<T>(string path, out T value, out string error) where T : class
        {
            try
            {
                value = Read<T>(path);
                error = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                value = null;
                error = exception.Message;
                return false;
            }
        }

        public static void Write<T>(string path, T value)
        {
            string json = Serialize(value);
            string fullPath = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            string temporaryPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, json, new UTF8Encoding(false));
                if (File.Exists(fullPath))
                {
                    File.Replace(temporaryPath, fullPath, null);
                }
                else
                {
                    File.Move(temporaryPath, fullPath);
                }
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        public static string PersistentPath(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || Path.GetFileName(fileName) != fileName)
            {
                throw new ArgumentException("请提供文件名，不包含目录。", nameof(fileName));
            }
            return Path.Combine(Application.persistentDataPath, fileName);
        }
    }
}
