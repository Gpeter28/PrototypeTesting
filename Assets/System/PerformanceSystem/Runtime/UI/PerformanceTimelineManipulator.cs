using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.PerformanceSystem
{
    public sealed class PerformanceTimelineManipulator : PointerManipulator
    {
        private readonly PerformanceTrackStrip strip;
        private PoseKeyframe draggedKey;
        private int pointer = -1;
        private float pendingTime;
        private float startX;

        public PerformanceTimelineManipulator(PerformanceTrackStrip strip)
        {
            this.strip = strip;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(Down);
            target.RegisterCallback<PointerMoveEvent>(Move);
            target.RegisterCallback<PointerUpEvent>(Up);
            target.RegisterCallback<PointerCaptureOutEvent>(CaptureLost);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(Down);
            target.UnregisterCallback<PointerMoveEvent>(Move);
            target.UnregisterCallback<PointerUpEvent>(Up);
            target.UnregisterCallback<PointerCaptureOutEvent>(CaptureLost);
        }

        private void Down(PointerDownEvent evt)
        {
            if (evt.button != 0 || strip.Editor.Director == null || strip.Editor.Director.EditableSequence == null)
            {
                return;
            }
            if (strip.TrackIndex >= 0)
            {
                strip.Editor.SelectTrack(strip.TrackIndex);
            }
            if (evt.localPosition.x < PerformanceTrackStrip.Gutter)
            {
                evt.StopPropagation();
                return;
            }
            pointer = evt.pointerId;
            startX = evt.localPosition.x;
            draggedKey = strip.HitKey(evt.localPosition.x);
            strip.Editor.SelectedKey = draggedKey;
            if (draggedKey != null)
            {
                strip.Editor.BeforeEdit("Move keyframe");
            }
            target.CapturePointer(pointer);
            if (draggedKey == null)
            {
                Scrub(evt.localPosition.x);
            }
            else
            {
                pendingTime = draggedKey.Time;
                strip.Editor.Seek(draggedKey.Time);
            }
            evt.StopPropagation();
        }

        private void Move(PointerMoveEvent evt)
        {
            if (pointer != evt.pointerId || !target.HasPointerCapture(pointer))
            {
                return;
            }
            Scrub(evt.localPosition.x);
            evt.StopPropagation();
        }

        private void Scrub(float x)
        {
            float seconds = strip.ToTime(x);
            if (draggedKey != null)
            {
                if (Mathf.Abs(x - startX) < 3f)
                {
                    return;
                }
                pendingTime = seconds;
            }
            strip.Editor.Seek(seconds);
        }

        private void Up(PointerUpEvent evt)
        {
            if (pointer != evt.pointerId)
            {
                return;
            }
            if (draggedKey != null)
            {
                strip.GetTrack().MoveKey(draggedKey, pendingTime);
                strip.Editor.AfterEdit();
                strip.Editor.Seek(pendingTime);
            }
            target.ReleasePointer(pointer);
            pointer = -1;
            draggedKey = null;
            evt.StopPropagation();
        }

        private void CaptureLost(PointerCaptureOutEvent evt)
        {
            pointer = -1;
            draggedKey = null;
        }
    }
}
