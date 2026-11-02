using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.UpgradeTreeSystem
{
    public sealed class UpgradeTreeRules
    {
        public UpgradeTreeAsset Tree { get; }
        public UpgradeTreeState State { get; }
        public List<string> ValidationErrors { get; }

        public UpgradeTreeRules(UpgradeTreeAsset tree, UpgradeTreeState state)
        {
            Tree = tree;
            State = state;
            State.Normalize();
            ValidationErrors = UpgradeTreeValidation.Validate(tree);
        }

        public int Level(UpgradeNode node)
        {
            if (node == null || node.MaxLevel < 1)
            {
                return 0;
            }
            return node.StartsUnlocked ? node.MaxLevel : Mathf.Clamp(State.Level(node.Id), 0, node.MaxLevel);
        }

        public float Effect(string stat)
        {
            if (ValidationErrors.Count > 0)
            {
                return 0f;
            }
            float total = 0f;
            foreach (UpgradeNode node in Tree.Nodes)
            {
                if (node == null || node.Effects == null)
                {
                    continue;
                }
                foreach (UpgradeEffect effect in node.Effects)
                {
                    if (effect != null && effect.Stat == stat)
                    {
                        total += effect.Amount * Level(node);
                    }
                }
            }
            return total;
        }

        public bool RequirementsMet(UpgradeNode node)
        {
            if (node == null || ValidationErrors.Count > 0)
            {
                return false;
            }
            if (node.StartsUnlocked)
            {
                return true;
            }
            bool prerequisites = node.Prerequisites.Count == 0 || node.PrerequisiteMode == UpgradeRequirementMode.All;
            foreach (UpgradePrerequisite requirement in node.Prerequisites)
            {
                bool met = requirement != null && Tree.Find(requirement.NodeId) != null && Level(Tree.Find(requirement.NodeId)) >= requirement.Level;
                prerequisites = Combine(prerequisites, met, node.PrerequisiteMode);
            }
            bool conditions = node.Conditions.Count == 0 || node.ConditionMode == UpgradeRequirementMode.All;
            foreach (UpgradeCondition condition in node.Conditions)
            {
                conditions = Combine(conditions, ConditionMet(condition), node.ConditionMode);
            }
            return prerequisites && conditions;
        }

        public bool CanBuy(string id, int coins, out string reason)
        {
            if (ValidationErrors.Count > 0)
            {
                reason = "升级树配置错误：" + ValidationErrors[0];
                return false;
            }
            UpgradeNode node = Tree.Find(id);
            if (node == null)
            {
                reason = "节点不存在";
                return false;
            }
            if (Level(node) >= node.MaxLevel)
            {
                reason = node.StartsUnlocked ? "初始能力，已拥有" : "已经达到最高等级";
                return false;
            }
            if (!RequirementsMet(node))
            {
                reason = "尚未满足解锁条件";
                return false;
            }
            int price = node.Price(Level(node));
            if (coins < price)
            {
                reason = "还差 " + (price - coins) + " 金币";
                return false;
            }
            reason = "可以升级";
            return true;
        }

        public bool Buy(string id, ref int coins, out string reason)
        {
            if (!CanBuy(id, coins, out reason))
            {
                return false;
            }
            UpgradeNode node = Tree.Find(id);
            int level = Level(node);
            coins -= node.Price(level);
            State.SetLevel(id, level + 1);
            return true;
        }

        public bool ConditionMet(UpgradeCondition condition)
        {
            if (condition == null)
            {
                return false;
            }
            if (condition.Kind == UpgradeConditionKind.StoryChapter)
            {
                return State.StoryChapter >= condition.Amount;
            }
            if (condition.Kind == UpgradeConditionKind.StoryFlag)
            {
                return !string.IsNullOrWhiteSpace(condition.Key) && State.StoryFlags.Contains(condition.Key);
            }
            if (condition.Kind == UpgradeConditionKind.Counter)
            {
                return !string.IsNullOrWhiteSpace(condition.Key) && State.Counter(condition.Key) >= condition.Amount;
            }
            return false;
        }

        public string DescribeRequirements(UpgradeNode node)
        {
            if (ValidationErrors.Count > 0)
            {
                return "配置需要修复：\n" + string.Join("\n", ValidationErrors);
            }
            global::System.Text.StringBuilder text = new global::System.Text.StringBuilder();
            if (node.Prerequisites.Count > 0)
            {
                text.AppendLine(node.PrerequisiteMode == UpgradeRequirementMode.All ? "前置节点 · 全部满足" : "前置节点 · 任意满足");
                foreach (UpgradePrerequisite requirement in node.Prerequisites)
                {
                    UpgradeNode parent = Tree.Find(requirement.NodeId);
                    bool met = parent != null && Level(parent) >= requirement.Level;
                    text.Append(met ? "✓ " : "○ ").Append(parent != null ? parent.Title : "缺失的前置节点");
                    text.Append("  ").Append(Level(parent)).Append(" / ").Append(requirement.Level).AppendLine(" 级");
                }
            }
            if (node.Conditions.Count > 0)
            {
                text.AppendLine().AppendLine(node.ConditionMode == UpgradeRequirementMode.All ? "附加条件 · 全部满足" : "附加条件 · 任意满足");
                foreach (UpgradeCondition condition in node.Conditions)
                {
                    text.Append(ConditionMet(condition) ? "✓ " : "○ ");
                    if (condition.Kind == UpgradeConditionKind.StoryChapter)
                    {
                        text.Append("到达剧情第 ").Append(condition.Amount).Append(" 章（当前 ").Append(State.StoryChapter).Append("）");
                    }
                    else if (condition.Kind == UpgradeConditionKind.Counter)
                    {
                        text.Append(string.IsNullOrEmpty(condition.Label) ? condition.Key : condition.Label).Append("  ");
                        text.Append(State.Counter(condition.Key)).Append(" / ").Append(condition.Amount);
                    }
                    else
                    {
                        text.Append(string.IsNullOrEmpty(condition.Label) ? condition.Key : condition.Label);
                    }
                    text.AppendLine();
                }
            }
            if (text.Length == 0)
            {
                text.Append("无额外解锁条件");
            }
            return text.ToString();
        }

        private static bool Combine(bool current, bool value, UpgradeRequirementMode mode)
        {
            return mode == UpgradeRequirementMode.All ? current && value : current || value;
        }
    }
}
