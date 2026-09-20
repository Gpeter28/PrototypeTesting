using Peter28.System.PerformanceSystem;

namespace Peter28.System.DialogueSystem
{
    public sealed class TimelineDialoguePerformance : IDialoguePerformance
    {
        private readonly PerformanceDirector director;

        public TimelineDialoguePerformance(PerformanceDirector director)
        {
            if (director.IsPreviewing)
            {
                throw new global::System.InvalidOperationException("Close the active timeline preview before starting dialogue.");
            }
            this.director = director;
            director.Seek(0f);
            director.Play();
        }

        public bool Tick(float deltaTime)
        {
            if (director == null || !director.IsPreviewing)
            {
                throw new global::System.InvalidOperationException("Timeline performance was interrupted.");
            }
            return !director.IsPlaying && director.TimeSeconds >= director.EditableSequence.Duration;
        }

        public void Dispose()
        {
            if (director != null)
            {
                director.EndPreview();
            }
        }
    }
}
