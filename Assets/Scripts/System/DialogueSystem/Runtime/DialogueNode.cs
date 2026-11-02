using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    [global::System.Serializable]
    public sealed class DialogueNode
    {
        public string Id;
        public string Speaker;
        [TextArea(2, 6)] public string Text;
        public string Next;
        public List<DialogueChoice> Choices = new List<DialogueChoice>();
        public List<DialogueAction> Actions = new List<DialogueAction>();
    }
}
