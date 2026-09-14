using global::System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Peter28.System.InventorySystem
{
    public static class BuildInventoryDemo
    {
        [MenuItem("Tools/Peter28/Inventory System/Build UIScene Demo")]
        public static void Main()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Exit Play mode first.");
            }
            // Save in-memory scene work before moving assets or changing the active scene.
            EditorSceneManager.SaveOpenScenes();
            string[] scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
            foreach (string guid in scenes)
            {
                string source = AssetDatabase.GUIDToAssetPath(guid);
                if (source.StartsWith("Assets/Scenes/", StringComparison.Ordinal))
                {
                    continue;
                }
                string destination = "Assets/Scenes/" + global::System.IO.Path.GetFileName(source);
                string error = AssetDatabase.MoveAsset(source, destination);
                if (!string.IsNullOrEmpty(error))
                {
                    throw new InvalidOperationException(error);
                }
                if (AssetDatabase.AssetPathToGUID(destination) != guid)
                {
                    throw new InvalidOperationException("Scene GUID changed: " + destination);
                }
            }
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/UIScene.unity");
            if (GameObject.Find("Inventory Experiment") != null)
            {
                Debug.Log("Inventory demo already exists; retained current scene.");
                return;
            }
            RectTransform root = Rect("Inventory Experiment", null, Vector2.zero, new Vector2(1120f, 720f));
            Canvas canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1120f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.gameObject.AddComponent<GraphicRaycaster>();
            RectTransform panel = Rect("Panel", root, Vector2.zero, new Vector2(1120f, 720f));
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.gameObject.AddComponent<Image>().color = new Color(0.045f, 0.065f, 0.10f);
            Label("Title", panel, new Vector2(40f, -22f), new Vector2(1040f, 40f), "INVENTORY / VIRTUAL SCROLL LAB", 27);
            Label("Hint", panel, new Vector2(40f, -67f), new Vector2(1040f, 30f), "1000 records  /  10 columns x 5 rows  /  Drag or mouse wheel to scroll", 17);
            InventoryScrollDemo demo = root.gameObject.AddComponent<InventoryScrollDemo>();
            demo.Status = Label("Status", panel, new Vector2(40f, -108f), new Vector2(1040f, 54f), "Press Play to begin", 17);
            RectTransform viewport = Rect("Viewport", panel, new Vector2(40f, -182f), new Vector2(994f, 404f));
            viewport.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.085f, 0.13f);
            viewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35f;
            scroll.viewport = viewport;
            RectTransform content = Rect("Content", viewport, Vector2.zero, new Vector2(0f, 404f));
            content.anchorMax = new Vector2(1f, 1f);
            scroll.content = content;
            RectTransform template = Rect("Cell Template", panel, Vector2.zero, new Vector2(94f, 76f));
            InventoryDemoCell cell = template.gameObject.AddComponent<InventoryDemoCell>();
            cell.Background = template.gameObject.AddComponent<Image>();
            cell.Button = template.gameObject.AddComponent<Button>();
            cell.Button.targetGraphic = cell.Background;
            cell.Label = Label("Label", template, new Vector2(4f, -4f), new Vector2(86f, 68f), "Item", 15);
            cell.Label.alignment = TextAnchor.MiddleCenter;
            template.gameObject.SetActive(false);
            demo.Grid = viewport.gameObject.AddComponent<VirtualInventoryGrid>();
            demo.Grid.Configure(scroll, template);
            demo.ModeButton = Button(panel, "Switch Mode", 40f);
            demo.PreviousButton = Button(panel, "Previous", 188f);
            demo.NextButton = Button(panel, "Next", 336f);
            demo.EndButton = Button(panel, "Last Page", 484f);
            demo.ReverseButton = Button(panel, "Reverse", 632f);
            demo.EmptyButton = Button(panel, "Empty", 780f);
            demo.ResetButton = Button(panel, "Reset 1000", 928f);
            Label("Footer", panel, new Vector2(40f, -654f), new Vector2(1040f, 35f), "Select a slot, scroll away and return: selection follows the item ID. Pool remains warm when switching modes.", 15);
            if (UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject events = new GameObject("EventSystem");
                events.AddComponent<UnityEngine.EventSystems.EventSystem>();
                events.AddComponent<InputSystemUIInputModule>();
            }
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Inventory demo built in Assets/Scenes/UIScene.unity; all scene GUIDs preserved.");
        }

        public static void FitLayout()
        {
            GameObject root = GameObject.Find("Inventory Experiment");
            root.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            RectTransform panel = root.transform.Find("Panel") as RectTransform;
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
            AssetDatabase.Refresh();
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Text Label(string name, Transform parent, Vector2 position, Vector2 size, string value, int fontSize)
        {
            Text label = Rect(name, parent, position, size).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.text = value;
            label.color = new Color(0.87f, 0.93f, 0.97f);
            label.raycastTarget = false;
            return label;
        }

        private static Button Button(Transform parent, string title, float x)
        {
            RectTransform rect = Rect(title, parent, new Vector2(x, -609f), new Vector2(140f, 36f));
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.12f, 0.29f, 0.35f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text label = Label("Label", rect, Vector2.zero, rect.sizeDelta, title, 16);
            label.alignment = TextAnchor.MiddleCenter;
            return button;
        }
    }
}
