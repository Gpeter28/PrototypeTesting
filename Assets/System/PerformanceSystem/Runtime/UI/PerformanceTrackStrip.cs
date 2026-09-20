using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.PerformanceSystem
{
    public sealed class PerformanceTrackStrip : VisualElement
    {
        public const float Gutter = 145f;
        public PerformanceEditorPanel Editor { get; }
        public int TrackIndex { get; }

        public PerformanceTrackStrip(PerformanceEditorPanel editor, int trackIndex)
        {
            Editor = editor;
            TrackIndex = trackIndex;
            AddToClassList("performance-strip");
            if (trackIndex < 0)
            {
                AddToClassList("performance-ruler");
            }
            generateVisualContent += Draw;
            this.AddManipulator(new PerformanceTimelineManipulator(this));
        }

        public float ToTime(float x)
        {
            float width = Mathf.Max(1f, contentRect.width - Gutter - 12f);
            return Editor.SnapTime((x - Gutter) / width * Editor.Director.EditableSequence.Duration);
        }

        public float ToX(float time)
        {
            return Gutter + time / Editor.Director.EditableSequence.Duration * Mathf.Max(1f, contentRect.width - Gutter - 12f);
        }

        public PoseKeyframe HitKey(float x)
        {
            PoseTrack track = GetTrack();
            if (track == null)
            {
                return null;
            }
            return track.Keys.Find(key => Mathf.Abs(ToX(key.Time) - x) <= 8f);
        }

        public PoseTrack GetTrack()
        {
            PerformanceSequence sequence = Editor.Director.EditableSequence;
            if (TrackIndex < 0 || TrackIndex >= sequence.Tracks.Count)
            {
                return null;
            }
            return sequence.Tracks[TrackIndex];
        }

        private void Draw(MeshGenerationContext context)
        {
            if (Editor.Director == null || Editor.Director.EditableSequence == null || contentRect.width <= Gutter)
            {
                return;
            }
            Painter2D painter = context.painter2D;
            float duration = Editor.Director.EditableSequence.Duration;
            float interval = Mathf.Max(1f, Mathf.Ceil(duration / Mathf.Max(2f, (contentRect.width - Gutter) / 65f)));
            for (float second = 0f; second <= duration; second += interval)
            {
                float x = ToX(second);
                painter.strokeColor = new Color(0.21f, 0.27f, 0.33f);
                painter.lineWidth = 1f;
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, TrackIndex < 0 ? 25f : 0f));
                painter.LineTo(new Vector2(x, contentRect.height));
                painter.Stroke();
                if (TrackIndex < 0)
                {
                    context.DrawText(second.ToString("0.#") + " s", new Vector2(x + 3f, 3f), 12f, new Color(0.75f, 0.83f, 0.87f), null);
                }
            }
            PoseTrack track = GetTrack();
            if (track != null)
            {
                Color color = Editor.SelectedTrackIndex == TrackIndex ? new Color(0.4f, 0.9f, 0.87f) : new Color(0.75f, 0.8f, 0.86f);
                context.DrawText(track.BindingId, new Vector2(8f, 10f), 13f, color, null);
                foreach (PoseKeyframe key in track.Keys)
                {
                    float x = ToX(key.Time);
                    painter.fillColor = key == Editor.SelectedKey ? new Color(1f, 0.72f, 0.31f) : color;
                    painter.BeginPath();
                    painter.MoveTo(new Vector2(x, 12f));
                    painter.LineTo(new Vector2(x + 6f, 19f));
                    painter.LineTo(new Vector2(x, 26f));
                    painter.LineTo(new Vector2(x - 6f, 19f));
                    painter.ClosePath();
                    painter.Fill();
                }
            }
            else
            {
                context.DrawText("SECONDS", new Vector2(8f, 10f), 12f, Color.gray, null);
            }
            float playhead = ToX(Editor.Director.TimeSeconds);
            painter.strokeColor = new Color(1f, 0.4f, 0.3f);
            painter.lineWidth = 2f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(playhead, 0f));
            painter.LineTo(new Vector2(playhead, contentRect.height));
            painter.Stroke();
        }
    }
}
