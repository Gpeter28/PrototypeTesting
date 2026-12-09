using global::System.Threading.Tasks;
using UnityEngine;

namespace Peter28.System.AudioSystem
{
    /// <summary>
    /// Backend boundary #1. All methods and task results are consumed on Unity's main thread.
    /// LoadAsync must return a non-null backend-owned payload or a failed task.
    /// Shutdown must cancel/finish outstanding loads and reclaim all native resources.
    /// A future Wwise adapter owns its Bank/Event dependencies inside that payload.
    /// </summary>
    public abstract class AudioBackend : MonoBehaviour
    {
        public abstract void Initialize();
        public abstract Task<object> LoadAsync(string eventId);
        public abstract void Release(object resource);
        public abstract AudioVoice CreateVoice(object resource, AudioPlayOptions options);
        public abstract void Shutdown();
    }
}
