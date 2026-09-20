using global::System;
using global::System.Collections.Generic;
using Peter28.System.CameraSystem;
using Peter28.System.PerformanceSystem;
using UnityEngine;

namespace Peter28.System.DialogueSystem
{
    public sealed class DialogueContext
    {
        private readonly Dictionary<string, IDialogueActor> actors = new Dictionary<string, IDialogueActor>();
        private readonly Dictionary<string, Transform> markers = new Dictionary<string, Transform>();
        private readonly Dictionary<string, PerformanceDirector> performances = new Dictionary<string, PerformanceDirector>();

        public ICameraDirector Camera { get; set; }

        public void BindActor(string id, IDialogueActor actor)
        {
            actors[id] = actor ?? throw new ArgumentNullException(nameof(actor));
        }

        public void BindMarker(string id, Transform marker)
        {
            markers[id] = marker;
        }

        public IDialogueActor GetActor(string id)
        {
            if (string.IsNullOrEmpty(id) || !actors.TryGetValue(id, out IDialogueActor actor))
            {
                throw new InvalidOperationException("Missing actor binding: " + id);
            }
            return actor;
        }

        public Transform GetMarker(string id)
        {
            if (string.IsNullOrEmpty(id) || !markers.TryGetValue(id, out Transform marker) || marker == null)
            {
                throw new InvalidOperationException("Missing marker binding: " + id);
            }
            return marker;
        }

        public ICameraDirector GetCamera()
        {
            return Camera ?? throw new InvalidOperationException("Missing camera binding.");
        }

        public void BindPerformance(string id, PerformanceDirector director)
        {
            performances[id] = director;
        }

        public PerformanceDirector GetPerformance(string id)
        {
            if (string.IsNullOrEmpty(id) || !performances.TryGetValue(id, out PerformanceDirector director) || director == null)
            {
                throw new InvalidOperationException("Missing performance binding: " + id);
            }
            return director;
        }
    }
}
