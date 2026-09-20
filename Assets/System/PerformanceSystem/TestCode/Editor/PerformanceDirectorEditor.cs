using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Peter28.System.PerformanceSystem
{
    [CustomEditor(typeof(PerformanceDirector))]
    public sealed class PerformanceDirectorEditor : Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            Button open = new Button(() =>
            {
                serializedObject.ApplyModifiedProperties();
                PerformanceEditorWindow.Open((PerformanceDirector)target);
            })
            {
                name = "open-performance-board",
                text = "打开策划演出编辑器",
                tooltip = "无需进入 Play，自动绑定当前 Director，编辑演出流程表、关键帧并预览场景。"
            };
            root.Insert(1, open);
            return root;
        }
    }
}
