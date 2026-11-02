using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    [CreateAssetMenu(menuName = "Peter28/Dialogue/Actions/Parallel")]
    public sealed class ParallelDialogueAction : DialogueAction
    {
        public List<DialogueAction> Actions = new List<DialogueAction>();

        public override IDialoguePerformance CreatePerformance(DialogueContext context)
        {
            ParallelDialoguePerformance result = new ParallelDialoguePerformance();
            try
            {
                foreach (DialogueAction action in Actions)
                {
                    if (action == null || action is ParallelDialogueAction)
                    {
                        throw new InvalidOperationException("Parallel groups require non-null leaf actions; nested groups are not supported.");
                    }
                    result.Add(action.CreatePerformance(context));
                }
                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
        }
    }
}
