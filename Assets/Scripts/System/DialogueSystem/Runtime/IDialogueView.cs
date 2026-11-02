using global::System;

namespace Peter28.System.DialogueSystem
{
    public interface IDialogueView
    {
        void ShowNode(DialogueNode node, Action<int> choose, Action advance);
        void SetReady(bool ready);
        void SetSelectedChoice(int index);
        void Hide();
    }
}
