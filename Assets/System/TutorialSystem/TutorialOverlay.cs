using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Peter28.System.TutorialSystem
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class TutorialOverlay : Graphic
    {
        private readonly List<Rect> holes = new List<Rect>();
        private readonly List<Rect> outlines = new List<Rect>();
        private readonly List<Rect> nextHoles = new List<Rect>();
        private readonly List<Rect> nextOutlines = new List<Rect>();
        private readonly List<float> xs = new List<float>();
        private readonly List<float> ys = new List<float>();
        private TutorialGuide guide;
        private Vector2Int lastScreen;
        private bool lastActive;
        internal GameObject Host { get; private set; }

        internal static TutorialOverlay Create(TutorialGuide guide)
        {
            var host = new GameObject("Tutorial input overlay", typeof(RectTransform), typeof(Canvas), typeof(TutorialRaycaster));
            if (host.scene != guide.gameObject.scene)
            {
                SceneManager.MoveGameObjectToScene(host, guide.gameObject.scene);
            }
            Canvas canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var mask = new GameObject("Tutorial focus", typeof(RectTransform), typeof(TutorialOverlay));
            var rect = (RectTransform)mask.transform;
            rect.SetParent(host.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var overlay = mask.GetComponent<TutorialOverlay>();
            overlay.raycastTarget = false;
            overlay.Host = host;
            overlay.guide = guide;
            var raycaster = host.GetComponent<TutorialRaycaster>();
            raycaster.Guide = guide;
            raycaster.Blocker = mask;
            return overlay;
        }

        private void LateUpdate()
        {
            if (guide == null)
            {
                return;
            }
            guide.GetVisibleRegions(nextHoles, nextOutlines);
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (lastScreen == screen && lastActive == guide.IsActive && EqualRects(holes, nextHoles)
                && EqualRects(outlines, nextOutlines))
            {
                return;
            }
            lastScreen = screen;
            lastActive = guide.IsActive;
            holes.Clear();
            holes.AddRange(nextHoles);
            outlines.Clear();
            outlines.AddRange(nextOutlines);
            SetVerticesDirty();
        }

        private static bool EqualRects(List<Rect> current, List<Rect> next)
        {
            if (current.Count != next.Count)
            {
                return false;
            }
            for (int i = 0; i < current.Count; i++)
            {
                if (current[i] != next[i])
                {
                    return false;
                }
            }
            return true;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (guide == null || !guide.IsActive || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }
            xs.Clear();
            ys.Clear();
            xs.Add(0);
            xs.Add(Screen.width);
            ys.Add(0);
            ys.Add(Screen.height);
            foreach (Rect hole in holes)
            {
                xs.Add(hole.xMin);
                xs.Add(hole.xMax);
                ys.Add(hole.yMin);
                ys.Add(hole.yMax);
            }
            xs.Sort();
            ys.Sort();
            var shade = new Color32(9, 13, 17, (byte)(outlines.Count > 0 ? 66 : 34));
            for (int x = 1; x < xs.Count; x++)
            {
                for (int y = 1; y < ys.Count; y++)
                {
                    Rect cell = Rect.MinMaxRect(xs[x - 1], ys[y - 1], xs[x], ys[y]);
                    if (cell.width > 0 && cell.height > 0 && !InsideHole(cell.center))
                    {
                        Quad(mesh, cell, shade);
                    }
                }
            }
            float width = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) / 480f, 1.5f, 3f);
            var accent = new Color32(255, 218, 132, 242);
            foreach (Rect rect in outlines)
            {
                Quad(mesh, Rect.MinMaxRect(rect.xMin, rect.yMin, rect.xMax, rect.yMin + width), accent);
                Quad(mesh, Rect.MinMaxRect(rect.xMin, rect.yMax - width, rect.xMax, rect.yMax), accent);
                Quad(mesh, Rect.MinMaxRect(rect.xMin, rect.yMin + width, rect.xMin + width, rect.yMax - width), accent);
                Quad(mesh, Rect.MinMaxRect(rect.xMax - width, rect.yMin + width, rect.xMax, rect.yMax - width), accent);
            }
        }

        private bool InsideHole(Vector2 point)
        {
            foreach (Rect hole in holes)
            {
                if (hole.Contains(point))
                {
                    return true;
                }
            }
            return false;
        }

        private void Quad(VertexHelper mesh, Rect screen, Color32 tint)
        {
            Rect local = rectTransform.rect;
            float left = local.xMin + screen.xMin * local.width / Screen.width;
            float right = local.xMin + screen.xMax * local.width / Screen.width;
            float bottom = local.yMin + screen.yMin * local.height / Screen.height;
            float top = local.yMin + screen.yMax * local.height / Screen.height;
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bottom), tint, Vector2.zero);
            mesh.AddVert(new Vector3(left, top), tint, Vector2.zero);
            mesh.AddVert(new Vector3(right, top), tint, Vector2.zero);
            mesh.AddVert(new Vector3(right, bottom), tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
