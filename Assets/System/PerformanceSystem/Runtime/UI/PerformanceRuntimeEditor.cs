using global::System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.PerformanceSystem
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class PerformanceRuntimeEditor : MonoBehaviour
    {
        public PerformanceDirector Director;
        public StyleSheet Stylesheet;
        public string SaveFileName = "performance-sequence.json";
        private PerformanceEditorPanel editor;

        public string SavePath
        {
            get
            {
                return Path.Combine(Application.persistentDataPath, Path.GetFileName(SaveFileName));
            }
        }

        private void OnEnable()
        {
            if (Director == null || Director.Sequence == null)
            {
                return;
            }
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            editor = new PerformanceEditorPanel(Director, Stylesheet);
            editor.AddToClassList("performance-runtime");
            editor.SaveRequested = Save;
            editor.LoadRequested = Load;
            root.Add(editor);
            editor.ShowMessage("运行时使用独立副本。保存为 JSON：" + SavePath);
        }

        private void Update()
        {
            editor?.Refresh();
        }

        public void Save()
        {
            PerformanceStorage.Save(Director.EditableSequence, SavePath);
            editor?.ShowMessage("已保存：" + SavePath);
        }

        public void Load()
        {
            Director.EndPreview();
            PerformanceStorage.Load(Director.EditableSequence, SavePath);
            Director.Seek(0f);
            editor?.RebuildTracks();
            editor?.ShowMessage("已载入：" + SavePath);
        }

        private void OnDisable()
        {
            if (Director != null)
            {
                Director.EndPreview();
            }
        }
    }
}
