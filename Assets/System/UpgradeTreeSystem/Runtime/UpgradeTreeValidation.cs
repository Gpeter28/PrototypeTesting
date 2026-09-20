using global::System.Collections.Generic;

namespace Peter28.System.UpgradeTreeSystem
{
    public static class UpgradeTreeValidation
    {
        public static List<string> Validate(UpgradeTreeAsset tree)
        {
            List<string> errors = new List<string>();
            if (tree == null || tree.Nodes == null || tree.Nodes.Count == 0)
            {
                errors.Add("升级树没有节点。");
                return errors;
            }
            HashSet<string> ids = new HashSet<string>();
            foreach (UpgradeNode node in tree.Nodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.Id) || !ids.Add(node.Id))
                {
                    errors.Add("存在空节点、空 ID 或重复 ID。");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(node.Title))
                {
                    errors.Add(node.Id + "：请填写节点名称。");
                }
                if (node.Cost < 0 || node.MaxLevel < 1 || node.MaxLevel > 100 || !Finite(node.CostGrowth) || node.CostGrowth < 1f)
                {
                    errors.Add(node.Title + "：价格、成长系数或最高等级无效（等级 1–100，成长系数至少 1）。");
                }
                if (!Finite(node.Position.x) || !Finite(node.Position.y))
                {
                    errors.Add(node.Title + "：节点位置无效。");
                }
                if (node.Prerequisites == null || node.Conditions == null || node.Effects == null)
                {
                    errors.Add(node.Title + "：条件或效果列表为空引用。");
                    continue;
                }
                if (node.StartsUnlocked && (node.Prerequisites.Count > 0 || node.Conditions.Count > 0))
                {
                    errors.Add(node.Title + "：初始拥有节点不能再设置解锁条件。");
                }
                HashSet<string> parents = new HashSet<string>();
                foreach (UpgradePrerequisite prerequisite in node.Prerequisites)
                {
                    UpgradeNode parent = prerequisite == null ? null : tree.Find(prerequisite.NodeId);
                    if (parent == null || parent == node || !parents.Add(parent.Id))
                    {
                        errors.Add(node.Title + "：前置节点缺失、重复或指向自身。");
                    }
                    else if (prerequisite.Level < 1 || prerequisite.Level > parent.MaxLevel)
                    {
                        errors.Add(node.Title + "：所需前置等级超过「" + parent.Title + "」的范围。");
                    }
                }
                foreach (UpgradeCondition condition in node.Conditions)
                {
                    if (condition == null || !global::System.Enum.IsDefined(typeof(UpgradeConditionKind), condition.Kind) || condition.Amount < 1 || (condition.Kind != UpgradeConditionKind.StoryChapter && string.IsNullOrWhiteSpace(condition.Key)))
                    {
                        errors.Add(node.Title + "：解锁条件缺少有效的类型、键或数量。");
                    }
                }
                foreach (UpgradeEffect effect in node.Effects)
                {
                    if (effect == null || string.IsNullOrWhiteSpace(effect.Stat) || !Finite(effect.Amount))
                    {
                        errors.Add(node.Title + "：升级效果缺少属性键或有效数值。");
                    }
                }
            }
            UpgradeNode root = tree.Find(tree.RootId);
            if (root == null || !root.StartsUnlocked)
            {
                errors.Add("中心起点必须存在，并设为初始拥有。");
            }
            Dictionary<string, int> visits = new Dictionary<string, int>();
            foreach (UpgradeNode node in tree.Nodes)
            {
                if (node != null && !string.IsNullOrEmpty(node.Id) && HasCycle(tree, node, visits))
                {
                    errors.Add("存在循环前置依赖，请断开回路。");
                    break;
                }
            }
            return errors;
        }

        private static bool HasCycle(UpgradeTreeAsset tree, UpgradeNode node, Dictionary<string, int> visits)
        {
            if (visits.TryGetValue(node.Id, out int visit))
            {
                return visit == 1;
            }
            visits[node.Id] = 1;
            if (node.Prerequisites != null)
            {
                foreach (UpgradePrerequisite prerequisite in node.Prerequisites)
                {
                    UpgradeNode parent = prerequisite == null ? null : tree.Find(prerequisite.NodeId);
                    if (parent != null && HasCycle(tree, parent, visits))
                    {
                        return true;
                    }
                }
            }
            visits[node.Id] = 2;
            return false;
        }

        private static bool Finite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
