using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Peter28.System.SkillSystem
{
    internal sealed class SkillAnimationPlayer
    {
        private PlayableGraph graph;
        private AnimationClipPlayable playable;
        private double elapsed;
        private double duration;

        public void Play(Animator target, AnimationClip clip)
        {
            Stop();
            if (target == null || !target.isActiveAndEnabled || clip == null || clip.legacy)
            {
                return;
            }
            graph = PlayableGraph.Create("Skill animation");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetSpeed(0d);
            AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Actor", target);
            output.SetSourcePlayable(playable);
            duration = clip.length;
            elapsed = 0d;
            graph.Play();
            graph.Evaluate(0f);
        }

        public void Tick(float deltaSeconds)
        {
            if (!graph.IsValid() || deltaSeconds <= 0f || !float.IsFinite(deltaSeconds))
            {
                return;
            }
            elapsed = global::System.Math.Min(duration, elapsed + deltaSeconds);
            playable.SetTime(elapsed);
            graph.Evaluate(0f);
        }

        public void Stop()
        {
            if (graph.IsValid())
            {
                graph.Destroy();
            }
        }
    }
}
