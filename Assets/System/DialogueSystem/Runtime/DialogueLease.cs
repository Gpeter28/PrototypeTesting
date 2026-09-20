using global::System;

namespace Peter28.System.DialogueSystem
{
    public sealed class DialogueLease : IDisposable
    {
        private Action release;

        public DialogueLease(Action release)
        {
            this.release = release;
        }

        public void Dispose()
        {
            Action callback = release;
            release = null;
            callback?.Invoke();
        }
    }
}
