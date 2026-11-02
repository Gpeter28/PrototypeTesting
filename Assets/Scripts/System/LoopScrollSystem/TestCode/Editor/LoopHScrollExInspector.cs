using Peter28.System.LoopScrollSystem;
using UnityEditor;

namespace Peter28.System.LoopScrollSystem
{
    [CustomEditor(typeof(LoopHScrollRectEx))]
    [CanEditMultipleObjects]
    public sealed class LoopHScrollExInspector : UnityEditor.UI.LoopScrollRectInspector
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("UseMultiPrefabs"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("PrefabItems"), true);
            serializedObject.ApplyModifiedProperties();
            base.OnInspectorGUI();
        }
    }
}
