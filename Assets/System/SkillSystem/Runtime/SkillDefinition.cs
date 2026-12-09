using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.SkillSystem
{
    [CreateAssetMenu(menuName = "Peter28/Skills/Skill", fileName = "New Skill")]
    public sealed class SkillDefinition : ScriptableObject
    {
        public string DisplayName = "新技能";
        [Min(1)] public int FramesPerSecond = 30;
        [Min(1)] public int TotalFrames = 20;
        public AnimationClip Animation;
        public List<SkillHitFrame> Hits = new List<SkillHitFrame>();

        private void OnValidate()
        {
            FramesPerSecond = Mathf.Max(1, FramesPerSecond);
            TotalFrames = Mathf.Max(1, TotalFrames);
            if (Hits == null)
            {
                Hits = new List<SkillHitFrame>();
            }
            foreach (SkillHitFrame hit in Hits)
            {
                if (hit == null)
                {
                    continue;
                }
                hit.Frame = Mathf.Clamp(hit.Frame, 0, TotalFrames - 1);
                hit.Damage = float.IsFinite(hit.Damage) ? Mathf.Max(0f, hit.Damage) : 0f;
                hit.Radius = float.IsFinite(hit.Radius) ? Mathf.Max(0.001f, hit.Radius) : 0.001f;
            }
        }
    }
}
