using UnityEngine;

namespace Peter28.System.AudioSystem
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class AudioSystemHost : MonoBehaviour
    {
        [SerializeField] private AudioBackend backend;
        [SerializeField] private float resourceIdleSeconds = 5f;
        [SerializeField] private int maximumRequests = 128;
        public AudioManager Manager { get; private set; }

        private void Awake()
        {
            if (backend == null)
            {
                backend = GetComponent<AudioBackend>();
            }
            if (backend == null)
            {
                Debug.LogError("AudioSystemHost requires an AudioBackend", this);
                enabled = false;
                return;
            }
            Manager = new AudioManager(backend)
            {
                ResourceIdleSeconds = Mathf.Max(0f, resourceIdleSeconds),
                MaxActiveRequests = Mathf.Max(1, maximumRequests)
            };
        }

        private void Update()
        {
            Manager?.Tick(Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            Manager?.Dispose();
            Manager = null;
        }
    }
}
