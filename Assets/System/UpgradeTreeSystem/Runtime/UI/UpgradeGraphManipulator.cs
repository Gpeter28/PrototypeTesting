using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.UpgradeTreeSystem
{
    public sealed class UpgradeGraphManipulator : PointerManipulator
    {
        private readonly UpgradeGraphCanvas canvas;
        private UpgradeNode moving;
        private Vector2 previous;
        private Vector2 offset;
        private bool dragging;
        private int pointerId;

        public UpgradeGraphManipulator(UpgradeGraphCanvas graph)
        {
            canvas = graph;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(Down);
            target.RegisterCallback<PointerMoveEvent>(Move);
            target.RegisterCallback<PointerUpEvent>(Up);
            target.RegisterCallback<PointerCaptureOutEvent>(LostCapture);
            target.RegisterCallback<WheelEvent>(Wheel);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(Down);
            target.UnregisterCallback<PointerMoveEvent>(Move);
            target.UnregisterCallback<PointerUpEvent>(Up);
            target.UnregisterCallback<PointerCaptureOutEvent>(LostCapture);
            target.UnregisterCallback<WheelEvent>(Wheel);
        }

        private void Down(PointerDownEvent evt)
        {
            if (evt.button < 0 || evt.button > 2)
            {
                return;
            }
            Vector2 local = canvas.WorldToLocal(evt.position);
            UpgradeNode node = canvas.HitNode(local);
            if (evt.button == 0 && node != null)
            {
                canvas.SelectNode(node.Id);
                if (!canvas.Editable)
                {
                    evt.StopPropagation();
                    return;
                }
                moving = node;
                offset = node.Position - canvas.LocalToGraph(local);
                canvas.BeforeMove?.Invoke(node.Id);
            }
            else
            {
                moving = null;
            }
            dragging = true;
            previous = local;
            pointerId = evt.pointerId;
            target.CapturePointer(pointerId);
            target.Focus();
            evt.StopPropagation();
        }

        private void Move(PointerMoveEvent evt)
        {
            if (!dragging || evt.pointerId != pointerId)
            {
                return;
            }
            Vector2 local = canvas.WorldToLocal(evt.position);
            if (moving != null)
            {
                Vector2 position = canvas.LocalToGraph(local) + offset;
                if (evt.shiftKey)
                {
                    position.x = Mathf.Round(position.x / 20f) * 20f;
                    position.y = Mathf.Round(position.y / 20f) * 20f;
                }
                canvas.MoveNode(moving, position);
            }
            else
            {
                canvas.PanBy(local - previous);
            }
            previous = local;
            evt.StopPropagation();
        }

        private void Up(PointerUpEvent evt)
        {
            if (dragging && evt.pointerId == pointerId)
            {
                Finish();
                target.ReleasePointer(pointerId);
                evt.StopPropagation();
            }
        }

        private void LostCapture(PointerCaptureOutEvent evt)
        {
            Finish();
        }

        private void Finish()
        {
            if (dragging && moving != null)
            {
                canvas.AfterMove?.Invoke(moving.Id);
            }
            dragging = false;
            moving = null;
        }

        private void Wheel(WheelEvent evt)
        {
            canvas.ZoomAt(canvas.WorldToLocal(evt.mousePosition), Mathf.Exp(-evt.delta.y * 0.06f));
            evt.StopPropagation();
        }
    }
}
