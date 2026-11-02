using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    public abstract class DialogueAction : ScriptableObject
    {
        public abstract IDialoguePerformance CreatePerformance(DialogueContext context);
    }
}
