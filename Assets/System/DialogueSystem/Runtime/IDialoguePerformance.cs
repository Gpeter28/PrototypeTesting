using global::System;

namespace Peter28.System.DialogueSystem
{
    public interface IDialoguePerformance : IDisposable
    {
        bool Tick(float deltaTime);
    }
}
