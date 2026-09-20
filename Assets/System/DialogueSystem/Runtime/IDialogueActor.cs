using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    public interface IDialogueActor
    {
        IDialoguePerformance MoveTo(Vector3 position, Quaternion rotation, float duration);
        IDialoguePerformance PlayAnimation(string state, int layer, float blendDuration, float duration);
    }
}
