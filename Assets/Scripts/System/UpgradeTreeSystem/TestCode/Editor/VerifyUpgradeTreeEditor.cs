using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.UpgradeTreeSystem
{
    // Each step runs in a separate editor update, like actual mouse and undo events.
    public static class VerifyUpgradeTreeEditor
    {
        private const string Path = "Assets/Scripts/System/UpgradeTreeSystem/TestCode/EditorVerification.asset";
        private static UpgradeTreeAsset original;
        private static UpgradeTreeAsset testTree;
        private static string movedId;
        private static string addedId;
        private static Vector2 oldPosition;

        public static void Prepare(UpgradeTreeAsset source)
        {
            Require(AssetDatabase.LoadAssetAtPath<UpgradeTreeAsset>(Path) == null, "Scratch asset must not already exist");
            original = source;
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), Path);
            testTree = AssetDatabase.LoadAssetAtPath<UpgradeTreeAsset>(Path);
            UpgradeTreeEditorWindow.Open(testTree);
        }

        public static string Drag()
        {
            UpgradeGraphCanvas canvas = EditorWindow.GetWindow<UpgradeTreeEditorWindow>().Graph;
            UpgradeNode node = testTree.Nodes[1];
            movedId = node.Id;
            oldPosition = node.Position;
            Vector2 start = canvas.LocalToWorld(canvas.GraphToLocal(oldPosition));
            Vector2 finish = start + new Vector2(65f, 35f);
            SendPointer(canvas, EventType.MouseDown, start);
            SendPointer(canvas, EventType.MouseDrag, finish);
            SendPointer(canvas, EventType.MouseUp, finish);
            Require(Vector2.Distance(testTree.Find(movedId).Position, oldPosition) > 40f, "Real pointer drag changes position");
            Require(!EditorUtility.IsDirty(testTree), "Pointer release saves the graph");
            return "PASS: pointer drag and save";
        }

        public static string UndoDrag()
        {
            Undo.PerformUndo();
            Require(Vector2.Distance(testTree.Find(movedId).Position, oldPosition) < 0.01f, "Drag undo restores position");
            return "PASS: drag undo";
        }

        public static string RedoAndAppend()
        {
            Undo.PerformRedo();
            Require(Vector2.Distance(testTree.Find(movedId).Position, oldPosition) > 40f, "Drag redo restores moved position");
            UpgradeTreeEditorWindow window = EditorWindow.GetWindow<UpgradeTreeEditorWindow>();
            window.Graph.SelectNode(movedId);
            window.AddChild();
            addedId = window.Graph.SelectedId;
            Require(testTree.Find(addedId).Prerequisites[0].NodeId == movedId, "Append child creates stable node and prerequisite");
            Require(!UpgradeTreeAuthoring.Connect(testTree, addedId, movedId, out _), "Connect refuses cycle");
            return "PASS: redo, append child and cycle rejection";
        }

        public static string EditFields()
        {
            VisualElement root = EditorWindow.GetWindow<UpgradeTreeEditorWindow>().rootVisualElement;
            root.Q<PropertyField>("Title").Q<TextField>().value = "保存验证节点";
            root.Q<PropertyField>("Cost").Q<IntegerField>().value = 123;
            return "Changed actual bound title and price fields; verify after the next editor update.";
        }

        public static string VerifyFieldsAndDelete()
        {
            Require(testTree.Find(addedId).Cost == 123 && testTree.Find(addedId).Title == "保存验证节点", "Actual inspector fields edit asset data");
            AssetDatabase.SaveAssetIfDirty(testTree);
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate);
            testTree = AssetDatabase.LoadAssetAtPath<UpgradeTreeAsset>(Path);
            Require(testTree.Find(addedId).Cost == 123 && testTree.Find(addedId).Title == "保存验证节点", "Content survives disk reimport");
            UpgradeTreeAuthoring.Delete(testTree, movedId);
            Require(UpgradeTreeValidation.Validate(testTree).Count > 0, "Deletion retains missing predecessor references");
            return "PASS: actual inspector edit, save/reimport and deletion protection";
        }

        public static string Finish()
        {
            try
            {
                Undo.PerformUndo();
                Require(testTree.Find(movedId) != null, "Deleted predecessor can be restored");
                UpgradeGraphCanvas canvas = EditorWindow.GetWindow<UpgradeTreeEditorWindow>().Graph;
                Vector2 local = new Vector2(250f, 180f);
                Vector2 point = canvas.LocalToGraph(local);
                canvas.ZoomAt(local, 1.2f);
                Require(Vector2.Distance(canvas.LocalToGraph(local), point) < 0.01f, "Zoom preserves cursor position");
                return "PASS: deletion undo and zoom. All authoring checks completed; scratch asset removed.";
            }
            finally
            {
                Cleanup();
            }
        }

        public static void Cleanup()
        {
            if (testTree != null)
            {
                Undo.ClearUndo(testTree);
            }
            if (original != null)
            {
                UpgradeTreeEditorWindow.Open(original);
            }
            AssetDatabase.DeleteAsset(Path);
            testTree = null;
        }

        private static void SendPointer(VisualElement target, EventType type, Vector2 point)
        {
            Event source = new Event
            {
                type = type,
                mousePosition = point,
                button = 0
            };
            if (type == EventType.MouseDown)
            {
                using (PointerDownEvent evt = PointerDownEvent.GetPooled(source))
                {
                    evt.target = target;
                    target.SendEvent(evt);
                }
            }
            else if (type == EventType.MouseDrag)
            {
                using (PointerMoveEvent evt = PointerMoveEvent.GetPooled(source))
                {
                    evt.target = target;
                    target.SendEvent(evt);
                }
            }
            else
            {
                using (PointerUpEvent evt = PointerUpEvent.GetPooled(source))
                {
                    evt.target = target;
                    target.SendEvent(evt);
                }
            }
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
