using Peter28.System.CameraSystem;

namespace Peter28.System.DialogueSystem
{
    public sealed class CameraDialoguePerformance : IDialoguePerformance
    {
        private readonly CameraTransition transition;

        public CameraDialoguePerformance(CameraTransition transition)
        {
            this.transition = transition;
        }

        public bool Tick(float deltaTime)
        {
            return transition.IsComplete || transition.IsCancelled;
        }

        public void Dispose()
        {
            transition.Cancel();
        }
    }
}
