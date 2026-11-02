using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    [CreateAssetMenu(menuName = "Peter28/Dialogue/Actions/Move Camera")]
    public sealed class MoveCameraAction : DialogueAction
    {
        public string MarkerId;
        [Min(0f)] public float Duration = 1f;

        public override IDialoguePerformance CreatePerformance(DialogueContext context)
        {
            Transform marker = context.GetMarker(MarkerId);
            return new CameraDialoguePerformance(context.GetCamera().MoveTo(marker.position, marker.rotation, Duration));
        }
    }
}
