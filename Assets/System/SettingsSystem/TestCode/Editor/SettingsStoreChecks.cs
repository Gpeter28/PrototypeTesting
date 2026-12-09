using global::System;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.SettingsSystem
{
    public static class SettingsStoreChecks
    {
        [MenuItem("Tools/Peter28/Settings/Verify Settings Store")]
        private static void Verify()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            string scope = "Check-" + Guid.NewGuid().ToString("N");
            var settings = new SettingsStore(scope);
            var other = new SettingsStore(scope + "-other");
            try
            {
                Require(!settings.Contains("mute") && settings.GetBool("mute", true), "missing key fallback");
                settings.SetBool("mute", false);
                settings.SetFloat("volume", 0.375f);
                settings.SetInt("quality", 2);
                settings.SetString("language", "简体中文");
                var reopened = new SettingsStore(scope);
                Require(reopened.Contains("mute") && !reopened.GetBool("mute", true), "saved false");
                Require(reopened.GetInt("quality") == 2 && reopened.GetFloat("volume") == 0.375f, "numeric values");
                Require(reopened.GetString("language") == "简体中文", "text value");
                Require(!other.Contains("mute"), "scope isolation");
                reopened.Remove("mute");
                Require(!settings.Contains("mute") && reopened.GetInt("quality") == 2, "reset one setting");
                return "PASS: setting defaults, saved false, integers, floats, text, reopen, isolation, reset.";
            }
            finally
            {
                settings.Remove("mute");
                settings.Remove("volume");
                settings.Remove("quality");
                settings.Remove("language");
            }
        }

        private static void Require(bool success, string rule)
        {
            if (!success)
            {
                throw new InvalidOperationException("Settings check failed: " + rule);
            }
        }
    }
}
