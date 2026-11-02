using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.UpgradeTreeSystem
{
    [CreateAssetMenu(menuName = "Peter28/Upgrade Tree/升级树")]
    public sealed class UpgradeTreeAsset : ScriptableObject
    {
        public string Title = "钓手成长图";
        public string RootId;
        public List<UpgradeNode> Nodes = new List<UpgradeNode>();

        public UpgradeNode Find(string id)
        {
            if (Nodes == null || string.IsNullOrEmpty(id))
            {
                return null;
            }
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i] != null && Nodes[i].Id == id)
                {
                    return Nodes[i];
                }
            }
            return null;
        }
    }
}
