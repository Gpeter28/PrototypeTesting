using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.TutorialSystem
{
    public sealed class TutorialTarget
    {
        private readonly Func<Rect> screenRect;
        private readonly Func<VisualElement> getElement;

        public string Action { get; }
        public bool Highlight { get; }

        public TutorialTarget(string action)
            : this(action, (Func<Rect>)null, false)
        {
        }

        public TutorialTarget(string action, Func<Rect> screenRect, bool highlight = true)
        {
            if (string.IsNullOrEmpty(action))
            {
                throw new ArgumentException("A tutorial target needs an action.", nameof(action));
            }
            Action = action;
            this.screenRect = screenRect;
            Highlight = highlight;
        }

        private TutorialTarget(string action, Func<VisualElement> element, bool highlight)
            : this(action, () => ElementToScreen(element()), highlight)
        {
            getElement = element;
        }

        public static TutorialTarget ForRect(string action, Func<RectTransform> getRect, bool highlight = true)
        {
            var corners = new Vector3[4];
            return new TutorialTarget(action, () => TransformToScreen(getRect(), corners), highlight);
        }

        public static TutorialTarget ForElement(string action, Func<VisualElement> getElement, bool highlight = true)
        {
            return new TutorialTarget(action, getElement, highlight);
        }

        internal Rect GetScreenRect()
        {
            return screenRect != null ? screenRect() : default;
        }

        internal bool MatchesElement(VisualElement picked, Vector2? panelPoint)
        {
            var element = getElement?.Invoke();
            if (element?.panel == null || picked == null || !element.enabledInHierarchy
                || !element.visible || element.resolvedStyle.display == DisplayStyle.None)
            {
                return false;
            }
            if (element != picked && !element.Contains(picked))
            {
                return false;
            }
            if (!panelPoint.HasValue)
            {
                return true;
            }
            var underPointer = element.panel.Pick(panelPoint.Value);
            return underPointer == element || (underPointer != null && element.Contains(underPointer));
        }

        private static Rect TransformToScreen(RectTransform rect, Vector3[] corners)
        {
            if (rect == null || !rect.gameObject.activeInHierarchy)
            {
                return default;
            }
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            if (canvas == null || !canvas.isActiveAndEnabled || !canvas.rootCanvas.isActiveAndEnabled)
            {
                return default;
            }
            Canvas root = canvas.rootCanvas;
            Camera camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            rect.GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            Vector2 max = min;
            for (int i = 1; i < corners.Length; i++)
            {
                Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(camera, corners[i]);
                min = Vector2.Min(min, screenPoint);
                max = Vector2.Max(max, screenPoint);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Rect ElementToScreen(VisualElement element)
        {
            if (element?.panel == null || !element.visible || !element.enabledInHierarchy)
            {
                return default;
            }
            Rect bounds = element.worldBound;
            for (var ancestor = element; ancestor != null; ancestor = ancestor.parent)
            {
                if (ancestor.resolvedStyle.display == DisplayStyle.None)
                {
                    return default;
                }
                if (ancestor is ScrollView scroll)
                {
                    Rect clip = scroll.contentViewport.worldBound;
                    bounds = Rect.MinMaxRect(Mathf.Max(bounds.xMin, clip.xMin), Mathf.Max(bounds.yMin, clip.yMin),
                        Mathf.Min(bounds.xMax, clip.xMax), Mathf.Min(bounds.yMax, clip.yMax));
                }
            }
            if (bounds.width <= 0 || bounds.height <= 0)
            {
                return default;
            }
            Vector2 origin = RuntimePanelUtils.ScreenToPanel(element.panel, Vector2.zero);
            Vector2 extent = RuntimePanelUtils.ScreenToPanel(element.panel, new Vector2(Screen.width, Screen.height)) - origin;
            if (extent.x <= 0 || extent.y <= 0)
            {
                return default;
            }
            float scaleX = Screen.width / extent.x;
            float scaleY = Screen.height / extent.y;
            return Rect.MinMaxRect((bounds.xMin - origin.x) * scaleX, Screen.height - (bounds.yMax - origin.y) * scaleY,
                (bounds.xMax - origin.x) * scaleX, Screen.height - (bounds.yMin - origin.y) * scaleY);
        }
    }
}
