using global::System;

namespace Peter28.System.AudioSystem
{
    /// <summary>Explicit preload ownership. Dispose is idempotent and main-thread only.</summary>
    public sealed class AudioResourceLease : IDisposable
    {
        private AudioManager manager;
        public string EventId { get; }
        public bool IsReady
        {
            get
            {
                return manager != null && manager.IsResourceReady(EventId);
            }
        }

        public string Error
        {
            get
            {
                return manager == null ? "Lease released" : manager.GetResourceError(EventId);
            }
        }

        internal AudioResourceLease(AudioManager manager, string eventId)
        {
            this.manager = manager;
            EventId = eventId;
        }

        public void Dispose()
        {
            if (manager == null)
            {
                return;
            }
            manager.ReleasePreload(EventId);
            manager = null;
        }
    }
}
