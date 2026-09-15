using global::System;

namespace Peter28.System.EventSystem
{
    public sealed class EventSubscription : IDisposable
    {
        private Action unsubscribe;

        internal EventSubscription(Action unsubscribe)
        {
            this.unsubscribe = unsubscribe;
        }

        public void Dispose()
        {
            if (unsubscribe == null)
            {
                return;
            }

            unsubscribe();
            unsubscribe = null;
        }
    }
}
