using Peter28.System.LoopScrollSystem;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Peter28.System.LoopScrollSystem
{
    public static class LoopScrollMenu
    {
        [MenuItem("GameObject/UI/Loop Horizontal Scroll Rect", false, 2151)]
        public static void Horizontal(MenuCommand command)
        {
            CreateExFromMenu(command, true);
        }

        [MenuItem("GameObject/UI/Loop Vertical Scroll Rect", false, 2152)]
        public static void Vertical(MenuCommand command)
        {
            CreateExFromMenu(command, false);
        }

        private static void CreateExFromMenu(MenuCommand command, bool horizontal)
        {
            GameObject parent = command.context as GameObject;
            if (parent == null)
            {
                parent = Selection.activeGameObject;
            }
            Canvas canvas = parent == null ? null : parent.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                canvas = CreateCanvas();
                Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Create Loop Canvas");
                parent = canvas.gameObject;
            }
            LoopScrollRectBase scroll = CreateExScroll(parent.transform, horizontal);
            RectTransform rect = (RectTransform)scroll.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = rect.anchorMin;
            foreach (Transform child in scroll.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = parent.layer;
            }
            Undo.RegisterCreatedObjectUndo(scroll.gameObject, "Create Loop Scroll Ex");
            EnsureEvents();
            Selection.activeGameObject = scroll.gameObject;
        }

        public static void BuildDemo()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new global::System.InvalidOperationException("Exit Play mode first.");
            }
            EditorSceneManager.SaveOpenScenes();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/UIScene.unity");
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "Inventory Experiment" || root.name == "Loop Scroll Demo")
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
            Canvas canvas = CreateCanvas();
            canvas.name = "Loop Scroll Demo";
            RectTransform board = Rect("Demo", canvas.transform, Vector2.zero, new Vector2(1120f, 760f));
            board.anchorMin = new Vector2(0.5f, 0.5f);
            board.anchorMax = board.anchorMin;
            board.pivot = board.anchorMin;
            board.gameObject.AddComponent<Image>().color = new Color(0.035f, 0.05f, 0.08f);
            Label(board, "LOOP SCROLL RECT / OBJECT POOL", new Vector2(40f, -20f), new Vector2(1040f, 42f), 27);
            LoopDemoTabs tabs = board.gameObject.AddComponent<LoopDemoTabs>();
            PooledLoopDemo vertical = CreateScroll(board, false);
            PooledLoopDemo horizontal = CreateScroll(board, true);
            ((RectTransform)vertical.transform).anchoredPosition = new Vector2(40f, -130f);
            ((RectTransform)horizontal.transform).anchoredPosition = new Vector2(40f, -130f);
            tabs.Vertical = vertical.gameObject;
            tabs.Horizontal = horizontal.gameObject;
            horizontal.gameObject.SetActive(false);
            Button(board, "Vertical", new Vector2(40f, -76f), tabs.ShowVertical);
            Button(board, "Horizontal", new Vector2(210f, -76f), tabs.ShowHorizontal);
            Label(board, "Cell number stays the same; item changes as the object is reused.\nClear returns cells to the pool. Refill rents them again. Toggle infinite to repeat records.", new Vector2(40f, -674f), new Vector2(1040f, 62f), 17);
            EnsureEvents();
            EditorSceneManager.SaveScene(scene);
            // The previous experimental implementation is explicitly replaced by this demo.
            AssetDatabase.DeleteAsset("Assets/Scripts/System/InventorySystem");
            AssetDatabase.SaveAssets();
        }

        public static LoopScrollExExample CreatePooledScroll(Transform parent, bool horizontal)
        {
            LoopScrollRectBase scroll = CreateExScroll(parent, horizontal);
            return scroll.gameObject.AddComponent<LoopScrollExExample>();
        }

        public static LoopScrollRectBase CreateExScroll(Transform parent, bool horizontal)
        {
            RectTransform root = Rect(horizontal ? "LoopHScrollRectEx" : "LoopVScrollRectEx", parent, Vector2.zero, new Vector2(600f, 400f));
            root.gameObject.SetActive(false);
            root.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.12f);
            root.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect("Content", root, Vector2.zero, root.sizeDelta);
            GridLayoutGroup layout = content.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(114f, 74f);
            layout.spacing = new Vector2(6f, 6f);
            layout.constraint = horizontal ? GridLayoutGroup.Constraint.FixedRowCount : GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;
            layout.startAxis = horizontal ? GridLayoutGroup.Axis.Vertical : GridLayoutGroup.Axis.Horizontal;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = horizontal ? ContentSizeFitter.FitMode.Unconstrained : ContentSizeFitter.FitMode.PreferredSize;
            RectTransform template = Rect("Cell Template", root, Vector2.zero, layout.cellSize);
            template.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.3f, 0.35f);
            LayoutElement element = template.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = layout.cellSize.x;
            element.preferredHeight = layout.cellSize.y;
            TextMeshProUGUI label = Rect("Label", template, Vector2.zero, layout.cellSize).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = 18f;
            label.text = "Item";
            label.color = new Color(0.88f, 0.94f, 0.98f);
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            template.gameObject.SetActive(false);
            LoopScrollRectPrefab entry = new LoopScrollRectPrefab
            {
                Key = "Item",
                Prefab = template.gameObject
            };
            LoopScrollRectBase scroll;
            if (horizontal)
            {
                LoopHScrollRectEx wrapper = root.gameObject.AddComponent<LoopHScrollRectEx>();
                wrapper.PrefabItems.Add(entry);
                scroll = wrapper;
            }
            else
            {
                LoopVScrollRectEx wrapper = root.gameObject.AddComponent<LoopVScrollRectEx>();
                wrapper.PrefabItems.Add(entry);
                scroll = wrapper;
            }
            scroll.content = content;
            scroll.viewport = root;
            scroll.horizontal = horizontal;
            scroll.vertical = !horizontal;
            scroll.scrollSensitivity = 35f;
            root.gameObject.SetActive(true);
            return scroll;
        }

        public static PooledLoopDemo CreateScroll(Transform parent, bool horizontal)
        {
            RectTransform root = Rect(horizontal ? "Horizontal Loop Scroll" : "Vertical Loop Scroll", parent, Vector2.zero, new Vector2(1040f, 530f));
            root.gameObject.SetActive(false);
            PooledLoopDemo demo = root.gameObject.AddComponent<PooledLoopDemo>();
            demo.Status = Label(root, "Press Play / 1000 records", Vector2.zero, new Vector2(1040f, 55f), 17);
            RectTransform viewport = Rect("Viewport", root, new Vector2(0f, -66f), new Vector2(994f, 404f));
            viewport.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.12f);
            viewport.gameObject.AddComponent<RectMask2D>();
            LoopScrollRect scroll;
            if (horizontal)
            {
                scroll = viewport.gameObject.AddComponent<LoopHorizontalScrollRect>();
            }
            else
            {
                scroll = viewport.gameObject.AddComponent<LoopVerticalScrollRect>();
            }
            RectTransform content = Rect("Content", viewport, Vector2.zero, viewport.sizeDelta);
            GridLayoutGroup layout = content.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(94f, 76f);
            layout.spacing = new Vector2(6f, 6f);
            layout.constraint = horizontal ? GridLayoutGroup.Constraint.FixedRowCount : GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = horizontal ? 5 : 10;
            layout.startAxis = horizontal ? GridLayoutGroup.Axis.Vertical : GridLayoutGroup.Axis.Horizontal;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = horizontal ? ContentSizeFitter.FitMode.Unconstrained : ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = horizontal;
            scroll.vertical = !horizontal;
            scroll.scrollSensitivity = 35f;
            scroll.movementType = LoopScrollRectBase.MovementType.Elastic;
            RectTransform pool = Rect("Pool (inactive cells)", root, Vector2.zero, Vector2.zero);
            pool.gameObject.SetActive(false);
            RectTransform template = Rect("Cell Template", pool, Vector2.zero, layout.cellSize);
            template.gameObject.AddComponent<Image>();
            LayoutElement element = template.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = layout.cellSize.x;
            element.preferredHeight = layout.cellSize.y;
            Text text = Label(template, "Item / Cell", Vector2.zero, layout.cellSize, 15);
            text.alignment = TextAnchor.MiddleCenter;
            template.gameObject.SetActive(false);
            demo.Scroll = scroll;
            demo.Template = template.gameObject;
            demo.PoolRoot = pool;
            Button(root, "Clear / Return", new Vector2(0f, -486f), demo.Clear);
            Button(root, "Refill / Rent", new Vector2(170f, -486f), demo.Reload);
            Button(root, "Jump to 500", new Vector2(340f, -486f), demo.JumpMiddle);
            Button(root, "Toggle infinite", new Vector2(510f, -486f), demo.ToggleInfinite);
            root.gameObject.SetActive(true);
            return demo;
        }

        private static Canvas CreateCanvas()
        {
            GameObject root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1120f, 760f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return canvas;
        }

        private static void EnsureEvents()
        {
            if (UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject events = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(InputSystemUIInputModule));
                Undo.RegisterCreatedObjectUndo(events, "Create EventSystem");
            }
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = rect.anchorMin;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Text Label(Transform parent, string value, Vector2 position, Vector2 size, int fontSize)
        {
            Text text = Rect("Label", parent, position, size).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.text = value;
            text.color = new Color(0.88f, 0.94f, 0.98f);
            text.raycastTarget = false;
            return text;
        }

        private static void Button(Transform parent, string title, Vector2 position, UnityAction action)
        {
            RectTransform rect = Rect(title, parent, position, new Vector2(160f, 36f));
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.1f, 0.3f, 0.35f);
            UnityEngine.UI.Button button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            UnityEventTools.AddPersistentListener(button.onClick, action);
            Label(rect, title, Vector2.zero, rect.sizeDelta, 16).alignment = TextAnchor.MiddleCenter;
        }
    }
}
