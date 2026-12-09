using global::System;
using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public static class VerifyFishingSettings
    {
        [MenuItem("Tools/Peter28/Fishing/Verify Settings Migration")]
        private static void Verify()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Run this migration check in Edit Mode.");
            }
            bool hadSave = PlayerPrefs.HasKey(FishingProgress.SaveKey);
            string previousSave = PlayerPrefs.GetString(FishingProgress.SaveKey);
            bool hadSetting = FishingProgress.Settings.Contains(FishingProgress.AutoBaitSetting);
            int previousSetting = FishingProgress.Settings.GetInt(FishingProgress.AutoBaitSetting);
            try
            {
                FishingProgress.Settings.Remove(FishingProgress.AutoBaitSetting);
                PlayerPrefs.DeleteKey(FishingProgress.SaveKey);
                FishingProgress fresh = FishingProgress.Load();
                Require(!fresh.AutoReplaceBait && !FishingProgress.Settings.Contains(FishingProgress.AutoBaitSetting), "new player default");
                const string oldSave = "{\"Coins\":87,\"CompletedTrips\":3,\"AutoReplaceBait\":true}";
                PlayerPrefs.SetString(FishingProgress.SaveKey, oldSave);
                FishingProgress migrated = FishingProgress.Load();
                Require(migrated.Coins == 87 && migrated.CompletedTrips == 3 && migrated.AutoReplaceBait, "legacy save migration");
                Require(FishingProgress.Settings.GetBool(FishingProgress.AutoBaitSetting), "legacy setting written");
                migrated.AutoReplaceBait = false;
                Require(PlayerPrefs.GetString(FishingProgress.SaveKey) == oldSave, "settings edit leaves progression untouched");
                FishingProgress reopened = FishingProgress.Load();
                Require(!reopened.AutoReplaceBait && reopened.Coins == 87, "explicit false beats stale legacy field");
                reopened.Save();
                Require(!PlayerPrefs.GetString(FishingProgress.SaveKey).Contains("AutoReplaceBait"), "new progress uses independent settings");
                return "PASS: first launch, legacy JSON migration, immediate option write, stable wallet and independent progression.";
            }
            finally
            {
                if (hadSave)
                {
                    PlayerPrefs.SetString(FishingProgress.SaveKey, previousSave);
                }
                else
                {
                    PlayerPrefs.DeleteKey(FishingProgress.SaveKey);
                }
                if (hadSetting)
                {
                    FishingProgress.Settings.SetInt(FishingProgress.AutoBaitSetting, previousSetting);
                }
                else
                {
                    FishingProgress.Settings.Remove(FishingProgress.AutoBaitSetting);
                }
            }
        }

        private static void Require(bool success, string rule)
        {
            if (!success)
            {
                throw new InvalidOperationException("Fishing settings check failed: " + rule);
            }
        }
    }
}
