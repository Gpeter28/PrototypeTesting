using global::System;

namespace Peter28.System.DialogueSystem
{
    public interface IDialogueInputLock
    {
        IDisposable Acquire();
    }
}
