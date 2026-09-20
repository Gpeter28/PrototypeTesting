using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    [CreateAssetMenu(menuName = "Peter28/Dialogue/Actions/Play Timeline")]
    public sealed class PlayTimelineAction : DialogueAction
    {
        public string PerformanceId = "performance";

        public override IDialoguePerformance CreatePerformance(DialogueContext context)
        {
            return new TimelineDialoguePerformance(context.GetPerformance(PerformanceId));
        }
    }
}
