using System;

namespace Peter28.System.TutorialSystem
{
    public sealed class TutorialStep
    {
        public string Id { get; }
        internal TutorialTarget[] Targets { get; }

        public TutorialStep(string id, params TutorialTarget[] targets)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("A tutorial step needs an id.", nameof(id));
            }
            Id = id;
            Targets = targets ?? Array.Empty<TutorialTarget>();
        }
    }
}
