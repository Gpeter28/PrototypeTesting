using global::System.Collections.Generic;

namespace Peter28.System.DialogueSystem
{
    public sealed class ParallelDialoguePerformance : IDialoguePerformance
    {
        private readonly List<IDialoguePerformance> children = new List<IDialoguePerformance>();

        public void Add(IDialoguePerformance performance)
        {
            children.Add(performance);
        }

        public bool Tick(float deltaTime)
        {
            for (int i = children.Count - 1; i >= 0; i--)
            {
                if (children[i].Tick(deltaTime))
                {
                    children[i].Dispose();
                    children.RemoveAt(i);
                }
            }
            return children.Count == 0;
        }

        public void Dispose()
        {
            foreach (IDialoguePerformance child in children)
            {
                child.Dispose();
            }
            children.Clear();
        }
    }
}
