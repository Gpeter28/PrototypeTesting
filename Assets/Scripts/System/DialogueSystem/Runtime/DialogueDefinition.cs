using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    [CreateAssetMenu(menuName = "Peter28/Dialogue/Dialogue")]
    public sealed class DialogueDefinition : ScriptableObject
    {
        public DialogueMode Mode;
        public string StartNode = "start";
        public List<DialogueNode> Nodes = new List<DialogueNode>();

        public bool TryValidate(out string error)
        {
            error = null;
            HashSet<string> ids = new HashSet<string>();
            if (Nodes == null || Nodes.Count == 0)
            {
                error = "Dialogue has no nodes.";
                return false;
            }
            foreach (DialogueNode node in Nodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.Id) || !ids.Add(node.Id))
                {
                    error = "Node IDs must be nonempty and unique.";
                    return false;
                }
            }
            if (string.IsNullOrEmpty(StartNode) || !ids.Contains(StartNode))
            {
                error = "Start node does not exist.";
                return false;
            }
            foreach (DialogueNode node in Nodes)
            {
                if (node.Choices == null || node.Actions == null)
                {
                    error = "Node collections cannot be null: " + node.Id;
                    return false;
                }
                if (!string.IsNullOrEmpty(node.Next) && !ids.Contains(node.Next))
                {
                    error = "Missing next node: " + node.Next;
                    return false;
                }
                if (node.Choices != null)
                {
                    foreach (DialogueChoice choice in node.Choices)
                    {
                        if (choice == null || (!string.IsNullOrEmpty(choice.Next) && !ids.Contains(choice.Next)))
                        {
                            error = "Invalid choice on node: " + node.Id;
                            return false;
                        }
                    }
                }
                if (node.Actions != null && node.Actions.Exists(action => action == null))
                {
                    error = "Missing action on node: " + node.Id;
                    return false;
                }
                if (Mode == DialogueMode.Direct && node.Actions != null && node.Actions.Count > 0)
                {
                    error = "Direct dialogue cannot contain performance actions.";
                    return false;
                }
            }
            return true;
        }

        public DialogueNode FindNode(string id)
        {
            return Nodes.Find(node => node.Id == id);
        }
    }
}
