using UnityEngine;

namespace Peter28.System.TalentTreeSystem
{
    [CreateAssetMenu(menuName = "Peter28/Talent Tree System/天赋树配置", fileName = "TalentTree")]
    public sealed class TalentTreeAsset : ScriptableObject
    {
        public TalentTreeData Data = new TalentTreeData();
    }
}
