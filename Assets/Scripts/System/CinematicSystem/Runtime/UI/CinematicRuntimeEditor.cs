using global::System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.CinematicSystem
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class CinematicRuntimeEditor : MonoBehaviour
    {
        public CinematicDirector Director;
        public StyleSheet Stylesheet;
        public string SaveFileName = "performance-sequence.json";
        private CinematicEditorPanel editor;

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
            editor = new CinematicEditorPanel(Director, Stylesheet);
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
            CinematicStorage.Save(Director.EditableSequence, SavePath);
            editor?.ShowMessage("已保存：" + SavePath);
        }

        public void Load()
        {
            Director.EndPreview();
            CinematicStorage.Load(Director.EditableSequence, SavePath);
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
