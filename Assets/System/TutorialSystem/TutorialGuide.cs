using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace Peter28.System.TutorialSystem
{
    [DisallowMultipleComponent]
    public sealed class TutorialGuide : MonoBehaviour
    {
        private TutorialStep[] steps = Array.Empty<TutorialStep>();
        private TutorialTarget[] persistentTargets = Array.Empty<TutorialTarget>();
        private readonly List<TutorialPanelGuard> panels = new List<TutorialPanelGuard>();
        private TutorialPointerHistory pointerHistory;
        private string preferenceKey;
        private TutorialOverlay overlay;
        private int transitionFrame = -1;
        private int releaseFrame = -1;
        private bool waitingForRelease;

        public event Action Changed;
        public int StepIndex { get; private set; } = -1;

        public bool IsActive
        {
            get
            {
                return StepIndex >= 0;
            }
        }

        public bool IsDismissed
        {
            get
            {
                return !string.IsNullOrEmpty(preferenceKey) && PlayerPrefs.GetInt(preferenceKey, 0) != 0;
            }
        }

        public void Configure(string preferenceKey, params TutorialStep[] steps)
        {
            Cancel();
            this.preferenceKey = preferenceKey;
            this.steps = steps ?? Array.Empty<TutorialStep>();
        }

        public void SetPersistentTargets(params TutorialTarget[] targets)
        {
            persistentTargets = targets ?? Array.Empty<TutorialTarget>();
        }

        public void GuardPanel(VisualElement root)
        {
            if (root == null)
            {
                return;
            }
            foreach (TutorialPanelGuard panel in panels)
            {
                if (panel.Root == root)
                {
                    return;
                }
            }
            panels.Add(new TutorialPanelGuard(this, root));
        }

        public void BeginIfNew()
        {
            if (!IsActive && !IsDismissed)
            {
                Begin();
            }
        }

        public void Begin()
        {
            if (isActiveAndEnabled && steps.Length > 0)
            {
                ChangeStep(0);
            }
        }

        public void Advance()
        {
            if (!IsActive)
            {
                return;
            }
            if (StepIndex + 1 < steps.Length)
            {
                ChangeStep(StepIndex + 1);
                return;
            }
            Finish();
        }

        public void Skip()
        {
            if (IsActive)
            {
                Finish();
            }
        }

        public void Cancel()
        {
            bool wasActive = IsActive;
            StepIndex = -1;
            waitingForRelease = false;
            transitionFrame = -1;
            releaseFrame = -1;
            ReleasePointerHistory();
            if (overlay != null)
            {
                overlay.gameObject.SetActive(false);
            }
            if (wasActive)
            {
                Changed?.Invoke();
            }
        }

        public bool AllowsAction(string action)
        {
            if (Application.isPlaying && transitionFrame == Time.frameCount)
            {
                return false;
            }
            return !IsActive || HasAction(persistentTargets, action) || HasAction(steps[StepIndex].Targets, action);
        }

        public bool AllowsPointer(string action, Vector2 screenPoint)
        {
            return AllowsPointer(action, screenPoint, null);
        }

        public bool AllowsPointer(string action, Vector2 screenPoint, ButtonControl button)
        {
            if (IsPointerQuarantined())
            {
                return false;
            }
            if (!IsActive)
            {
                return true;
            }
            if (string.IsNullOrEmpty(action))
            {
                return false;
            }
            if (pointerHistory != null && !(button == null ? pointerHistory.AllowsCurrent(action) : pointerHistory.Allows(action, button)))
            {
                return false;
            }
            // A persistent control such as Skip owns its hole even when the battlefield extends under it.
            if (ContainsPoint(persistentTargets, screenPoint, null))
            {
                return ContainsPoint(persistentTargets, screenPoint, action);
            }
            return ContainsPoint(steps[StepIndex].Targets, screenPoint, action);
        }

        internal void GetPointerActions(Vector2 point, List<string> actions)
        {
            actions.Clear();
            if (IsActive)
            {
                CollectActions(persistentTargets, point, actions);
                if (actions.Count == 0)
                {
                    CollectActions(steps[StepIndex].Targets, point, actions);
                }
            }
        }

        private static void CollectActions(TutorialTarget[] targets, Vector2 point, List<string> actions)
        {
            foreach (TutorialTarget target in targets)
            {
                if (target.GetScreenRect().Contains(point))
                {
                    actions.Add(target.Action);
                }
            }
        }

        internal bool BlocksScreenPoint(Vector2 screenPoint)
        {
            if (IsPointerQuarantined())
            {
                return true;
            }
            return IsActive && !ContainsPoint(persistentTargets, screenPoint, null)
                && !ContainsPoint(steps[StepIndex].Targets, screenPoint, null);
        }

        internal bool AllowsPanelTarget(VisualElement picked, Vector2? panelPoint)
        {
            if (IsPointerQuarantined())
            {
                return false;
            }
            return !IsActive || ContainsElement(persistentTargets, picked, panelPoint)
                || ContainsElement(steps[StepIndex].Targets, picked, panelPoint);
        }

        internal void GetVisibleRegions(List<Rect> holes, List<Rect> outlines)
        {
            holes.Clear();
            outlines.Clear();
            if (IsActive)
            {
                CollectRects(steps[StepIndex].Targets, holes, outlines);
                CollectRects(persistentTargets, holes, outlines);
            }
        }

        private void Finish()
        {
            if (!string.IsNullOrEmpty(preferenceKey))
            {
                PlayerPrefs.SetInt(preferenceKey, 1);
                PlayerPrefs.Save();
            }
            ChangeStep(-1);
        }

        private void ChangeStep(int index)
        {
            StepIndex = index;
            if (Application.isPlaying)
            {
                transitionFrame = Time.frameCount;
                waitingForRelease = IsPointerHeld();
                if (index < 0)
                {
                    ReleasePointerHistory();
                }
                else if (pointerHistory == null)
                {
                    pointerHistory = new TutorialPointerHistory(this);
                }
                else
                {
                    pointerHistory.Clear();
                }
                if (overlay == null)
                {
                    overlay = TutorialOverlay.Create(this);
                }
                overlay.gameObject.SetActive(true);
            }
            Changed?.Invoke();
        }

        private static bool HasAction(TutorialTarget[] targets, string action)
        {
            foreach (TutorialTarget target in targets)
            {
                if (target.Action == action)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ContainsPoint(TutorialTarget[] targets, Vector2 point, string action)
        {
            foreach (TutorialTarget target in targets)
            {
                if ((action == null || target.Action == action) && target.GetScreenRect().Contains(point))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ContainsElement(TutorialTarget[] targets, VisualElement picked, Vector2? point)
        {
            foreach (TutorialTarget target in targets)
            {
                if (target.MatchesElement(picked, point))
                {
                    return true;
                }
            }
            return false;
        }

        private static void CollectRects(TutorialTarget[] targets, List<Rect> holes, List<Rect> outlines)
        {
            foreach (TutorialTarget target in targets)
            {
                Rect rect = target.GetScreenRect();
                float left = Mathf.Max(0, rect.xMin);
                float bottom = Mathf.Max(0, rect.yMin);
                float right = Mathf.Min(Screen.width, rect.xMax);
                float top = Mathf.Min(Screen.height, rect.yMax);
                if (right > left && top > bottom)
                {
                    Rect clipped = Rect.MinMaxRect(left, bottom, right, top);
                    holes.Add(clipped);
                    if (target.Highlight)
                    {
                        outlines.Add(clipped);
                    }
                }
            }
        }

        private static bool IsPointerHeld()
        {
            Mouse mouse = Mouse.current;
            return (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed))
                || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
                || (Pen.current != null && Pen.current.tip.isPressed);
        }

        private bool IsPointerQuarantined()
        {
            if (!Application.isPlaying)
            {
                return false;
            }
            if (waitingForRelease && !IsPointerHeld())
            {
                waitingForRelease = false;
                releaseFrame = Time.frameCount;
            }
            return waitingForRelease || releaseFrame == Time.frameCount || transitionFrame == Time.frameCount;
        }

        private void ReleasePointerHistory()
        {
            pointerHistory?.Dispose();
            pointerHistory = null;
        }

        private void LateUpdate()
        {
            if (!IsPointerQuarantined() && !IsActive && overlay != null && overlay.gameObject.activeSelf)
            {
                overlay.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            Cancel();
        }

        private void OnDestroy()
        {
            foreach (TutorialPanelGuard panel in panels)
            {
                panel.Dispose();
            }
            if (overlay != null)
            {
                Destroy(overlay.Host);
            }
        }
    }
}
