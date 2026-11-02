using UnityEditor;
using UnityEngine;

namespace Peter28.System.UpgradeTreeSystem
{
    public static class UpgradeTreeAuthoring
    {
        public static UpgradeNode AddNode(UpgradeTreeAsset tree, string parentId)
        {
            Undo.RegisterCompleteObjectUndo(tree, "添加升级节点");
            UpgradeNode parent = tree.Find(parentId);
            UpgradeNode node = new UpgradeNode
            {
                Id = global::System.Guid.NewGuid().ToString("N"),
                Position = parent != null ? parent.Position + new Vector2(180f, 100f) : new Vector2(0f, 200f)
            };
            if (parent != null)
            {
                node.Prerequisites.Add(new UpgradePrerequisite
                {
                    NodeId = parent.Id,
                    Level = 1
                });
            }
            tree.Nodes.Add(node);
            EditorUtility.SetDirty(tree);
            return node;
        }

        public static bool Connect(UpgradeTreeAsset tree, string parentId, string childId, out string reason)
        {
            UpgradeNode parent = tree.Find(parentId);
            UpgradeNode child = tree.Find(childId);
            if (parent == null || child == null || parent == child || child.StartsUnlocked)
            {
                reason = "请选择两个不同节点，初始拥有节点不能作为后继。";
                return false;
            }
            foreach (UpgradePrerequisite prerequisite in child.Prerequisites)
            {
                if (prerequisite.NodeId == parentId)
                {
                    reason = "该前置关系已经存在。";
                    return false;
                }
            }
            UpgradePrerequisite edge = new UpgradePrerequisite
            {
                NodeId = parentId,
                Level = 1
            };
            // 先在内存中检查候选关系，验证通过后再记录真正的编辑操作。
            child.Prerequisites.Add(edge);
            bool cycle = UpgradeTreeValidation.Validate(tree).Contains("存在循环前置依赖，请断开回路。");
            child.Prerequisites.Remove(edge);
            if (cycle)
            {
                reason = "这条连线会造成循环依赖，已拒绝。";
                return false;
            }
            Undo.RegisterCompleteObjectUndo(tree, "连接升级节点");
            child.Prerequisites.Add(edge);
            EditorUtility.SetDirty(tree);
            reason = "已添加前置关系。";
            return true;
        }

        public static bool Delete(UpgradeTreeAsset tree, string id)
        {
            UpgradeNode node = tree.Find(id);
            if (node == null || id == tree.RootId)
            {
                return false;
            }
            Undo.RegisterCompleteObjectUndo(tree, "删除升级节点");
            tree.Nodes.Remove(node);
            // 保留指向已删除节点的引用，让验证器提示修复，避免静默放宽解锁条件。
            EditorUtility.SetDirty(tree);
            return true;
        }
    }
}
