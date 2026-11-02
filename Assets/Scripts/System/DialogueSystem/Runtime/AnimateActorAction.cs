using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    [CreateAssetMenu(menuName = "Peter28/Dialogue/Actions/Animate Actor")]
    public sealed class AnimateActorAction : DialogueAction
    {
        public string ActorId;
        public string StateName;
        public int Layer;
        [Min(0f)] public float BlendDuration = 0.15f;
        [Min(0f)] public float Duration = 1f;

        public override IDialoguePerformance CreatePerformance(DialogueContext context)
        {
            return context.GetActor(ActorId).PlayAnimation(StateName, Layer, BlendDuration, Duration);
        }
    }
}
