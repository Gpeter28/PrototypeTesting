using global::System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Peter28.System.UpgradeTreeSystem
{
    public sealed class UpgradeNodeInspector : ScrollView
    {
        private readonly UpgradeTreeEditorWindow owner;
        private SerializedObject serializedTree;

        public UpgradeNodeInspector(UpgradeTreeEditorWindow window)
        {
            owner = window;
            AddToClassList("upgrade-inspector");
        }

        public void ShowNode(UpgradeTreeAsset tree, UpgradeNode node)
        {
            this.Unbind();
            Clear();
            if (tree == null || node == null)
            {
                Add(new HelpBox("点击节点编辑内容。左键拖动节点；滚轮缩放；拖动空白处平移。", HelpBoxMessageType.Info));
                return;
            }
            Label heading = new Label(node.Title);
            heading.AddToClassList("upgrade-inspector-title");
            Add(heading);
            TextField identifier = new TextField("稳定 ID")
            {
                value = node.Id,
                isReadOnly = true
            };
            identifier.tooltip = "存档与前置关系使用此 ID；改名和移动不会改变它。";
            Add(identifier);
            serializedTree = new SerializedObject(tree);
            SerializedProperty data = serializedTree.FindProperty("Nodes").GetArrayElementAtIndex(tree.Nodes.IndexOf(node));
            Field(data, "Title", "名称");
            Field(data, "Description", "说明");
            Field(data, "Symbol", "图标文字");
            Field(data, "Icon", "图标 Sprite（可选）");
            Field(data, "Position", "画布位置");
            Section("购买设置");
            Field(data, "Cost", "首级价格");
            Field(data, "CostGrowth", "逐级价格倍率");
            Field(data, "MaxLevel", "最高等级");
            Field(data, "StartsUnlocked", "初始拥有（直接满级）");
            Section("前置节点");
            Field(data, "PrerequisiteMode", "组合：All 全部 / Any 任意");
            for (int i = 0; i < node.Prerequisites.Count; i++)
            {
                AddPrerequisiteRow(tree, node, i);
            }
            Button addPrerequisite = new Button(() =>
            {
                owner.Modify("增加前置条件", () =>
                {
                    node.Prerequisites.Add(new UpgradePrerequisite
                    {
                        NodeId = tree.RootId,
                        Level = 1
                    });
                });
            })
            {
                text = "+ 增加前置条件"
            };
            Add(addPrerequisite);
            Section("章节、剧情标记与计数条件");
            Field(data, "ConditionMode", "组合：All 全部 / Any 任意");
            Add(new HelpBox("StoryChapter：到达章节；StoryFlag：完成指定剧情标记；Counter：累计数量。前置组与附加条件组之间始终为 AND。", HelpBoxMessageType.Info));
            Field(data, "Conditions", "附加条件列表");
            Section("每级升级效果");
            Add(new HelpBox("钓鱼属性键：efficiency 节能等级；speed 速度等级；radius 范围等级；helpers 钓手人数；energy 每份能量；bait 备用鱼饵数；population 鱼群容量；restock 补充速度加成（0.25 = +25%）。支持自定义键与一个节点包含多个效果。", HelpBoxMessageType.Info));
            Field(data, "Effects", "效果列表");
            Section("编辑操作");
            Add(new Button(owner.AddChild)
            {
                text = "从此节点追加后继"
            });
            Button delete = new Button(owner.DeleteSelected)
            {
                text = "删除此节点（可撤销）"
            };
            delete.SetEnabled(node.Id != tree.RootId);
            Add(delete);
            Add(new HelpBox("删除节点后，其下游会保留缺失前置提示；请手动替换或移除这些条件。Ctrl+Z 可撤销。", HelpBoxMessageType.Info));
            this.Bind(serializedTree);
        }

        private void AddPrerequisiteRow(UpgradeTreeAsset tree, UpgradeNode node, int index)
        {
            UpgradePrerequisite requirement = node.Prerequisites[index];
            List<string> choices = new List<string>
            {
                "（缺失 / 未选择）"
            };
            List<string> ids = new List<string>
            {
                ""
            };
            int selected = 0;
            foreach (UpgradeNode other in tree.Nodes)
            {
                if (other == node)
                {
                    continue;
                }
                ids.Add(other.Id);
                choices.Add(other.Title + " · " + other.Id.Substring(0, UnityEngine.Mathf.Min(5, other.Id.Length)));
                if (other.Id == requirement.NodeId)
                {
                    selected = choices.Count - 1;
                }
            }
            VisualElement row = new VisualElement();
            row.AddToClassList("upgrade-prerequisite-row");
            PopupField<string> picker = new PopupField<string>(choices, selected);
            picker.AddToClassList("upgrade-parent-picker");
            picker.RegisterValueChangedCallback(evt =>
            {
                owner.Modify("修改前置节点", () =>
                {
                    requirement.NodeId = ids[choices.IndexOf(evt.newValue)];
                });
            });
            row.Add(picker);
            IntegerField rank = new IntegerField
            {
                value = requirement.Level,
                tooltip = "需要前置节点达到的等级"
            };
            rank.AddToClassList("upgrade-rank-field");
            rank.RegisterValueChangedCallback(evt =>
            {
                owner.Modify("修改前置等级", () =>
                {
                    requirement.Level = evt.newValue;
                });
            });
            row.Add(rank);
            row.Add(new Button(() =>
            {
                owner.Modify("移除前置条件", () =>
                {
                    node.Prerequisites.RemoveAt(index);
                });
            })
            {
                text = "×"
            });
            Add(row);
        }

        private void Field(SerializedProperty data, string property, string label)
        {
            PropertyField field = new PropertyField(data.FindPropertyRelative(property), label);
            field.name = property;
            field.RegisterCallback<SerializedPropertyChangeEvent>(evt =>
            {
                owner.ContentChanged();
            });
            Add(field);
        }

        private void Section(string title)
        {
            Label label = new Label(title);
            label.AddToClassList("upgrade-inspector-section");
            Add(label);
        }
    }
}
