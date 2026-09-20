using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Peter28.System.PerformanceSystem
{
    [CustomEditor(typeof(PerformanceRuntimeEditor))]
    public sealed class PerformanceRuntimeEditorInspector : Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            HelpBox help = new HelpBox("请先设置下方的 Director，再打开策划演出编辑器。", HelpBoxMessageType.Info);
            Button open = new Button(() =>
            {
                serializedObject.ApplyModifiedProperties();
                PerformanceDirector director = ((PerformanceRuntimeEditor)target).Director;
                if (director == null)
                {
                    if (help.parent == null)
                    {
                        root.Insert(2, help);
                    }
                    return;
                }
                help.RemoveFromHierarchy();
                PerformanceEditorWindow.Open(director);
            })
            {
                name = "open-performance-board",
                text = "打开策划演出编辑器",
                tooltip = "在 Editor 模式打开当前组件绑定的 Director，无需进入 Play。"
            };
            root.Insert(1, open);
            return root;
        }
    }
}
