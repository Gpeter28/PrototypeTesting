namespace Peter28.System.SkillSystem
{
    public interface ISkillHitReceiver
    {
        void ReceiveSkillHit(SkillCaster source, SkillHitFrame hit, float damage);
    }
}
