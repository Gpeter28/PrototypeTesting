using UnityEditor;
using UnityEngine;

namespace Peter28.System.UpgradeTreeSystem
{
    public static class VerifyUpgradeTree
    {
        [MenuItem("Tools/Peter28/Upgrade Tree/验证解锁与存档规则")]
        public static void MenuRun()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            UpgradeTreeAsset tree = ScriptableObject.CreateInstance<UpgradeTreeAsset>();
            try
            {
                UpgradeNode root = Node("root", 1, 0);
                root.StartsUnlocked = true;
                UpgradeNode first = Node("first", 3, 10);
                UpgradeNode second = Node("second", 2, 40);
                first.Prerequisites.Add(Parent("root", 1));
                first.Effects.Add(new UpgradeEffect
                {
                    Stat = "speed",
                    Amount = 2f
                });
                second.Prerequisites.Add(Parent("first", 2));
                second.Conditions.Add(new UpgradeCondition
                {
                    Kind = UpgradeConditionKind.StoryChapter,
                    Amount = 2
                });
                tree.RootId = root.Id;
                tree.Nodes.Add(root);
                tree.Nodes.Add(first);
                tree.Nodes.Add(second);
                UpgradeTreeState state = new UpgradeTreeState();
                UpgradeTreeRules rules = new UpgradeTreeRules(tree, state);
                Require(rules.ValidationErrors.Count == 0, "Valid seed graph");
                int coins = 1000;
                Require(rules.Level(root) == 1 && !rules.Buy("root", ref coins, out _), "Free center is already owned");
                Require(!rules.Buy("second", ref coins, out _) && coins == 1000, "Locked node cannot charge coins");
                Require(rules.Buy("first", ref coins, out _) && coins == 990, "Buy first rank");
                Require(rules.Buy("first", ref coins, out _) && coins == 974, "Rank price growth");
                Require(!rules.RequirementsMet(second), "Chapter condition still blocks after prerequisites");
                state.StoryChapter = 2;
                Require(rules.Buy("second", ref coins, out _), "Chapter advancement unlocks node");
                Require(rules.Effect("speed") == 4f, "Effects aggregate per purchased rank");
                first.Title = "Renamed";
                first.Position = new Vector2(300f, -120f);
                tree.Nodes.Reverse();
                Require(rules.Level(first) == 2, "Name, position and list order do not change save identity");
                UpgradeTreeState restored = JsonUtility.FromJson<UpgradeTreeState>(JsonUtility.ToJson(state));
                UpgradeTreeRules loaded = new UpgradeTreeRules(tree, restored);
                Require(loaded.Level(first) == 2 && restored.StoryChapter == 2, "Save round trip");
                second.Conditions.Clear();
                second.Conditions.Add(new UpgradeCondition
                {
                    Kind = UpgradeConditionKind.StoryFlag,
                    Key = "letter_read"
                });
                second.Conditions.Add(new UpgradeCondition
                {
                    Kind = UpgradeConditionKind.Counter,
                    Key = "fish",
                    Amount = 10
                });
                Require(!rules.RequirementsMet(second), "Story flag and counter block");
                state.StoryFlags.Add("letter_read");
                Require(!rules.RequirementsMet(second), "All conditions need both entries");
                second.ConditionMode = UpgradeRequirementMode.Any;
                Require(rules.RequirementsMet(second), "Any condition allows one entry");
                second.ConditionMode = UpgradeRequirementMode.All;
                state.SetCounter("fish", 10);
                Require(rules.RequirementsMet(second), "Counter satisfies threshold");
                second.Prerequisites.Add(Parent("root", 1));
                state.SetLevel("first", 0);
                Require(!rules.RequirementsMet(second), "All prerequisites require every predecessor");
                second.PrerequisiteMode = UpgradeRequirementMode.Any;
                Require(rules.RequirementsMet(second), "Any prerequisite permits an alternate route");
                state.SetLevel("first", 3);
                int previous = coins;
                Require(!rules.Buy("first", ref coins, out _) && coins == previous, "Level cap is enforced atomically");
                Require(!rules.Buy("missing", ref coins, out _), "Unknown node rejected");
                coins = 0;
                Require(!rules.Buy("second", ref coins, out _) && coins == 0, "Insufficient funds never go negative");
                first.Prerequisites.Add(Parent("second", 1));
                Require(UpgradeTreeValidation.Validate(tree).Contains("存在循环前置依赖，请断开回路。"), "Cycles are detected");
                first.Prerequisites.RemoveAt(first.Prerequisites.Count - 1);
                second.Prerequisites[0].NodeId = "deleted_parent";
                UpgradeTreeRules invalid = new UpgradeTreeRules(tree, state);
                coins = 1000;
                Require(!invalid.Buy("first", ref coins, out _) && coins == 1000, "Invalid graph fails closed");
                second.Prerequisites[0].NodeId = "first";
                second.Prerequisites[0].Level = 99;
                Require(UpgradeTreeValidation.Validate(tree).Count > 0, "Impossible prerequisite rank detected");
                return "PASS: center grant, prerequisite ranks, ALL/ANY groups, chapters, story flags, counters, pricing, rank caps, stable IDs, save reload, missing links and cycles.";
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tree);
            }
        }

        private static UpgradeNode Node(string id, int maximum, int cost)
        {
            return new UpgradeNode
            {
                Id = id,
                Title = id,
                MaxLevel = maximum,
                Cost = cost,
                CostGrowth = 1.6f
            };
        }

        private static UpgradePrerequisite Parent(string id, int level)
        {
            return new UpgradePrerequisite
            {
                NodeId = id,
                Level = level
            };
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new global::System.InvalidOperationException(message);
            }
        }
    }
}
