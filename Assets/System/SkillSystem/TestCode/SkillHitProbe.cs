using UnityEngine;

namespace Peter28.System.SkillSystem
{
    public sealed class SkillHitProbe : MonoBehaviour, ISkillHitReceiver
    {
        public int HitCount { get; private set; }
        public float DamageTaken { get; private set; }

        public void ReceiveSkillHit(SkillCaster source, SkillHitFrame hit, float damage)
        {
            HitCount++;
            DamageTaken += damage;
        }
    }
}
