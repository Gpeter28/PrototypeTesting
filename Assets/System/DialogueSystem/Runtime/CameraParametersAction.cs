using Peter28.System.CameraSystem;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    [CreateAssetMenu(menuName = "Peter28/Dialogue/Actions/Camera Parameters")]
    public sealed class CameraParametersAction : DialogueAction
    {
        public CameraParameters Parameters = new CameraParameters
        {
            FieldOfView = 45f,
            NearClip = 0.3f,
            FarClip = 1000f,
            OrthographicSize = 5f
        };
        [Min(0f)] public float Duration = 1f;

        public override IDialoguePerformance CreatePerformance(DialogueContext context)
        {
            return new CameraDialoguePerformance(context.GetCamera().ChangeParameters(Parameters, Duration));
        }
    }
}
