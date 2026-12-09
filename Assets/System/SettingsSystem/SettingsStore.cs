using global::System;
using UnityEngine;

namespace Peter28.System.SettingsSystem
{
    public sealed class SettingsStore
    {
        private readonly string prefix;

        public SettingsStore(string scope)
        {
            if (string.IsNullOrWhiteSpace(scope) || scope.Contains("/"))
            {
                throw new ArgumentException("Use a non-empty scope without '/'.", nameof(scope));
            }
            prefix = "Peter28.Settings.v1/" + scope + "/";
        }

        public bool Contains(string name)
        {
            return PlayerPrefs.HasKey(Key(name));
        }

        public bool GetBool(string name, bool fallback = false)
        {
            int value = PlayerPrefs.GetInt(Key(name), fallback ? 1 : 0);
            if (value != 0 && value != 1)
            {
                return fallback;
            }
            return value == 1;
        }

        public int GetInt(string name, int fallback = 0)
        {
            return PlayerPrefs.GetInt(Key(name), fallback);
        }

        public float GetFloat(string name, float fallback = 0f)
        {
            return PlayerPrefs.GetFloat(Key(name), fallback);
        }

        public string GetString(string name, string fallback = "")
        {
            return PlayerPrefs.GetString(Key(name), fallback);
        }

        public void SetBool(string name, bool value)
        {
            SetInt(name, value ? 1 : 0);
        }

        public void SetInt(string name, int value)
        {
            PlayerPrefs.SetInt(Key(name), value);
            PlayerPrefs.Save();
        }

        public void SetFloat(string name, float value)
        {
            PlayerPrefs.SetFloat(Key(name), value);
            PlayerPrefs.Save();
        }

        public void SetString(string name, string value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            PlayerPrefs.SetString(Key(name), value);
            PlayerPrefs.Save();
        }

        public void Remove(string name)
        {
            PlayerPrefs.DeleteKey(Key(name));
            PlayerPrefs.Save();
        }

        private string Key(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A setting needs a name.", nameof(name));
            }
            return prefix + name;
        }
    }
}
