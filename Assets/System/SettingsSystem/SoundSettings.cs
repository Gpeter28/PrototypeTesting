using global::System;

namespace Peter28.System.SettingsSystem
{
    public static class SoundSettings
    {
        private static readonly SettingsStore Store = new SettingsStore("Audio");
        private const string MuteKey = "Muted";
        public static event Action<bool> MuteChanged;

        public static bool Muted
        {
            get
            {
                return Store.GetBool(MuteKey);
            }
            set
            {
                if (value == Muted)
                {
                    return;
                }
                Store.SetBool(MuteKey, value);
                MuteChanged?.Invoke(value);
            }
        }
    }
}
