using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.TutorialSystem
{
    internal sealed class TutorialPanelGuard : IDisposable
    {
        private readonly TutorialGuide guide;
        private readonly HashSet<int> deniedPresses = new HashSet<int>();
        public VisualElement Root { get; }

        public TutorialPanelGuard(TutorialGuide guide, VisualElement root)
        {
            this.guide = guide;
            Root = root;
            root.RegisterCallback<PointerDownEvent>(Down, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerMoveEvent>(Move, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(Up, TrickleDown.TrickleDown);
            root.RegisterCallback<ClickEvent>(Click, TrickleDown.TrickleDown);
            root.RegisterCallback<WheelEvent>(Wheel, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyDownEvent>(Key, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyUpEvent>(Key, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(Key, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationCancelEvent>(Key, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationMoveEvent>(Navigate, TrickleDown.TrickleDown);
        }

        public void Dispose()
        {
            Root.UnregisterCallback<PointerDownEvent>(Down, TrickleDown.TrickleDown);
            Root.UnregisterCallback<PointerMoveEvent>(Move, TrickleDown.TrickleDown);
            Root.UnregisterCallback<PointerUpEvent>(Up, TrickleDown.TrickleDown);
            Root.UnregisterCallback<ClickEvent>(Click, TrickleDown.TrickleDown);
            Root.UnregisterCallback<WheelEvent>(Wheel, TrickleDown.TrickleDown);
            Root.UnregisterCallback<KeyDownEvent>(Key, TrickleDown.TrickleDown);
            Root.UnregisterCallback<KeyUpEvent>(Key, TrickleDown.TrickleDown);
            Root.UnregisterCallback<NavigationSubmitEvent>(Key, TrickleDown.TrickleDown);
            Root.UnregisterCallback<NavigationCancelEvent>(Key, TrickleDown.TrickleDown);
            Root.UnregisterCallback<NavigationMoveEvent>(Navigate, TrickleDown.TrickleDown);
        }

        private bool Allowed(EventBase evt, Vector2? point)
        {
            return guide.AllowsPanelTarget(evt.target as VisualElement, point);
        }

        private void Down(PointerDownEvent evt)
        {
            deniedPresses.Remove(evt.pointerId);
            if (!Allowed(evt, evt.position))
            {
                deniedPresses.Add(evt.pointerId);
                evt.StopImmediatePropagation();
            }
        }

        private void Move(PointerMoveEvent evt)
        {
            if ((guide.IsActive && evt.pressedButtons != 0 && deniedPresses.Contains(evt.pointerId)) || !Allowed(evt, evt.position))
            {
                evt.StopImmediatePropagation();
            }
        }

        private void Up(PointerUpEvent evt)
        {
            if ((guide.IsActive && deniedPresses.Contains(evt.pointerId)) || !Allowed(evt, evt.position))
            {
                if (Root.panel?.GetCapturingElement(evt.pointerId) is VisualElement capture)
                {
                    capture.ReleasePointer(evt.pointerId);
                }
                evt.StopImmediatePropagation();
            }
        }

        private void Click(ClickEvent evt)
        {
            if ((guide.IsActive && deniedPresses.Contains(evt.pointerId)) || !Allowed(evt, evt.position))
            {
                evt.StopImmediatePropagation();
            }
        }

        private void Wheel(WheelEvent evt)
        {
            if (!Allowed(evt, evt.mousePosition))
            {
                evt.StopImmediatePropagation();
            }
        }

        private void Key(EventBase evt)
        {
            if (!Allowed(evt, null))
            {
                evt.StopImmediatePropagation();
            }
        }

        private void Navigate(NavigationMoveEvent evt)
        {
            if (guide.IsActive)
            {
                evt.StopImmediatePropagation();
            }
        }
    }
}
