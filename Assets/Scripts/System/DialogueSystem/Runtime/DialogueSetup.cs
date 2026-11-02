using Peter28.System.CameraSystem;
using Peter28.System.CinematicSystem;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    [DefaultExecutionOrder(-100)]
    public sealed class DialogueSetup : MonoBehaviour
    {
        public DialogueRunner Runner;
        public DialogueView View;
        public DialogueInputLock InputLock;
        public CameraDirector Camera;
        public DialogueActor[] Actors = new DialogueActor[0];
        public DialogueMarker[] Markers = new DialogueMarker[0];
        public CinematicDirector[] Performances = new CinematicDirector[0];

        private void Awake()
        {
            Configure();
        }

        public void Configure()
        {
            DialogueContext context = new DialogueContext
            {
                Camera = Camera
            };
            foreach (DialogueActor actor in Actors)
            {
                if (actor != null)
                {
                    context.BindActor(actor.ActorId, actor);
                }
            }
            foreach (DialogueMarker marker in Markers)
            {
                if (marker != null)
                {
                    context.BindMarker(marker.MarkerId, marker.transform);
                }
            }
            Runner.Configure(View, InputLock, context);
            foreach (CinematicDirector performance in Performances)
            {
                if (performance != null)
                {
                    context.BindPerformance(performance.PerformanceId, performance);
                }
            }
        }
    }
}
