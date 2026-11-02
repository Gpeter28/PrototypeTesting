using global::System;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.UpgradeTreeSystem
{
    public sealed class UpgradeTreeEditorWindow : EditorWindow
    {
        public const string GraphStyle = "Assets/Scripts/System/UpgradeTreeSystem/Runtime/UI/UpgradeTree.uss";
        private const string EditorStyle = "Assets/Scripts/System/UpgradeTreeSystem/TestCode/Editor/UpgradeTreeEditor.uss";
        [SerializeField] private UpgradeTreeAsset tree;
        [SerializeField] private string selectedId;
        private UpgradeGraphCanvas graph;
        private UpgradeNodeInspector inspector;
        private Label status;
        private int dragUndoGroup;

        public UpgradeGraphCanvas Graph { get; private set; }

        [MenuItem("Tools/Peter28/Upgrade Tree/编辑升级树")]
        public static void Open()
        {
            UpgradeTreeEditorWindow window = GetWindow<UpgradeTreeEditorWindow>();
            window.titleContent = new GUIContent("升级树 · 策划编辑器");
            window.minSize = new Vector2(1060f, 650f);
            window.Show();
        }

        public static void Open(UpgradeTreeAsset asset)
        {
            Open();
            UpgradeTreeEditorWindow window = GetWindow<UpgradeTreeEditorWindow>();
            window.tree = asset;
            window.selectedId = asset.RootId;
            window.CreateGUI();
            window.Focus();
        }

        [OnOpenAsset]
        private static bool OpenAsset(EntityId entityId, int line)
        {
            UpgradeTreeAsset asset = EditorUtility.EntityIdToObject(entityId) as UpgradeTreeAsset;
            if (asset == null)
            {
                return false;
            }
            Open(asset);
            return true;
        }

        public void CreateGUI()
        {
            rootVisualElement.Clear();
            rootVisualElement.styleSheets.Clear();
            rootVisualElement.UnregisterCallback<KeyDownEvent>(KeyDown);
            rootVisualElement.AddToClassList("upgrade-editor");
            rootVisualElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(GraphStyle));
            rootVisualElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(EditorStyle));
            VisualElement toolbar = new VisualElement();
            toolbar.AddToClassList("upgrade-toolbar");
            ObjectField assetField = new ObjectField
            {
                objectType = typeof(UpgradeTreeAsset),
                allowSceneObjects = false,
                value = tree
            };
            assetField.AddToClassList("upgrade-asset-field");
            assetField.RegisterValueChangedCallback(evt =>
            {
                tree = evt.newValue as UpgradeTreeAsset;
                selectedId = tree != null ? tree.RootId : null;
                CreateGUI();
            });
            toolbar.Add(assetField);
            ToolbarButton(toolbar, "新建资源", NewAsset);
            ToolbarButton(toolbar, "+ 节点", AddNode);
            ToolbarButton(toolbar, "+ 后继", AddChild);
            ToolbarButton(toolbar, "连接 →", StartConnection);
            ToolbarButton(toolbar, "全图", () =>
            {
                graph?.FrameAll();
            });
            ToolbarButton(toolbar, "保存", Save);
            rootVisualElement.Add(toolbar);
            if (EditorApplication.isPlaying)
            {
                toolbar.SetEnabled(false);
                rootVisualElement.Add(new HelpBox("退出 Play Mode 后可编辑配置。运行中的解锁状态可以在游戏里查看。", HelpBoxMessageType.Info));
                return;
            }
            VisualElement body = new VisualElement();
            body.AddToClassList("upgrade-editor-body");
            graph = new UpgradeGraphCanvas
            {
                Editable = true
            };
            Graph = graph;
            graph.Selected = id =>
            {
                selectedId = id;
                inspector.ShowNode(tree, tree.Find(id));
            };
            graph.BeforeMove = id =>
            {
                Undo.IncrementCurrentGroup();
                dragUndoGroup = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("拖动升级节点");
            };
            graph.PositionEdited = (id, position) =>
            {
                // Use the same serialized channel as the inspector so undo captures both values.
                SerializedObject data = new SerializedObject(tree);
                int index = tree.Nodes.IndexOf(tree.Find(id));
                SerializedProperty node = data.FindProperty("Nodes").GetArrayElementAtIndex(index);
                node.FindPropertyRelative("Position").vector2Value = position;
                data.ApplyModifiedProperties();
            };
            graph.AfterMove = id =>
            {
                Undo.CollapseUndoOperations(dragUndoGroup);
                EditorUtility.SetDirty(tree);
                AssetDatabase.SaveAssetIfDirty(tree);
                inspector.ShowNode(tree, tree.Find(id));
            };
            graph.ConnectionRequested = (parent, child) =>
            {
                UpgradeTreeAuthoring.Connect(tree, parent, child, out string reason);
                Refresh();
                status.text = reason;
            };
            body.Add(graph);
            inspector = new UpgradeNodeInspector(this);
            body.Add(inspector);
            rootVisualElement.Add(body);
            status = new Label("拖节点调整布局 · Shift 对齐网格 · 滚轮缩放 · 空白处 / 中键平移 · Ctrl+Z 撤销 · Ctrl+S 保存");
            status.AddToClassList("upgrade-editor-status");
            rootVisualElement.Add(status);
            rootVisualElement.RegisterCallback<KeyDownEvent>(KeyDown);
            graph.Bind(tree, true);
            if (tree != null)
            {
                graph.SelectNode(tree.Find(selectedId) != null ? selectedId : tree.RootId);
                Validate();
            }
        }

        public void Modify(string label, Action change)
        {
            if (tree == null || EditorApplication.isPlaying)
            {
                return;
            }
            Undo.RegisterCompleteObjectUndo(tree, label);
            change();
            EditorUtility.SetDirty(tree);
            Refresh();
            AssetDatabase.SaveAssetIfDirty(tree);
        }

        public void ContentChanged()
        {
            if (tree == null)
            {
                return;
            }
            EditorUtility.SetDirty(tree);
            graph.Bind(tree);
            Validate();
            AssetDatabase.SaveAssetIfDirty(tree);
        }

        public void AddChild()
        {
            if (tree == null || EditorApplication.isPlaying)
            {
                return;
            }
            UpgradeNode node = UpgradeTreeAuthoring.AddNode(tree, selectedId);
            selectedId = node.Id;
            Refresh();
        }

        public void DeleteSelected()
        {
            if (!EditorApplication.isPlaying && tree != null && UpgradeTreeAuthoring.Delete(tree, selectedId))
            {
                selectedId = tree.RootId;
                Refresh();
            }
        }

        private void AddNode()
        {
            if (tree == null || EditorApplication.isPlaying)
            {
                return;
            }
            selectedId = UpgradeTreeAuthoring.AddNode(tree, null).Id;
            Refresh();
        }

        private void StartConnection()
        {
            if (tree != null && !string.IsNullOrEmpty(selectedId) && !EditorApplication.isPlaying)
            {
                graph.ConnectionSourceId = selectedId;
                status.text = "已选前置「" + tree.Find(selectedId).Title + "」，请点击后继节点。";
            }
        }

        private void NewAsset()
        {
            if (EditorApplication.isPlaying)
            {
                return;
            }
            string path = EditorUtility.SaveFilePanelInProject("新建升级树", "NewUpgradeTree", "asset", "选择升级树资源保存位置");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            UpgradeTreeAsset asset = CreateInstance<UpgradeTreeAsset>();
            UpgradeNode root = new UpgradeNode
            {
                Id = Guid.NewGuid().ToString("N"),
                Title = "起点",
                Position = Vector2.zero,
                StartsUnlocked = true,
                Cost = 0
            };
            asset.Nodes.Add(root);
            asset.RootId = root.Id;
            AssetDatabase.CreateAsset(asset, path);
            tree = asset;
            selectedId = root.Id;
            CreateGUI();
        }

        private void Refresh()
        {
            if (tree == null || graph == null || EditorApplication.isPlaying)
            {
                return;
            }
            graph.Bind(tree);
            graph.SelectNode(tree.Find(selectedId) != null ? selectedId : tree.RootId);
            Validate();
            AssetDatabase.SaveAssetIfDirty(tree);
        }

        private void Validate()
        {
            var issues = UpgradeTreeValidation.Validate(tree);
            status.text = issues.Count == 0 ? "配置有效 · " + tree.Nodes.Count + " 个节点 · 拖动布局 / Shift 网格 / 滚轮缩放 / Ctrl+Z 撤销" : "配置需要修复：" + string.Join("  |  ", issues);
            status.tooltip = string.Join("\n", issues);
        }

        private void Save()
        {
            if (tree != null)
            {
                AssetDatabase.SaveAssetIfDirty(tree);
                Validate();
            }
        }

        private void KeyDown(KeyDownEvent evt)
        {
            if (evt.actionKey && evt.keyCode == KeyCode.S)
            {
                Save();
                evt.StopPropagation();
            }
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += Refresh;
            EditorApplication.playModeStateChanged += PlayChanged;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Refresh;
            EditorApplication.playModeStateChanged -= PlayChanged;
        }

        private void PlayChanged(PlayModeStateChange state)
        {
            CreateGUI();
        }

        private static void ToolbarButton(VisualElement toolbar, string label, Action action)
        {
            toolbar.Add(new Button(action)
            {
                text = label
            });
        }
    }
}
