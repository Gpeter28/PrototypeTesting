using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    [CreateAssetMenu(menuName = "Peter28/Dialogue/Actions/Move Actor")]
    public sealed class MoveActorAction : DialogueAction
    {
        public string ActorId;
        public string MarkerId;
        [Min(0f)] public float Duration = 1f;

        public override IDialoguePerformance CreatePerformance(DialogueContext context)
        {
            Transform marker = context.GetMarker(MarkerId);
            return context.GetActor(ActorId).MoveTo(marker.position, marker.rotation, Duration);
        }
    }
}
