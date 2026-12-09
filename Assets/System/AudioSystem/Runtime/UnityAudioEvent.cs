using UnityEngine;

namespace Peter28.System.AudioSystem
{
    [global::System.Serializable]
    public sealed class UnityAudioEvent
    {
        public string Id;
        public AudioClip Clip;
        [Tooltip("Resources-relative path without extension; used if Clip is empty.")]
        public string ResourcesPath;
    }
}
