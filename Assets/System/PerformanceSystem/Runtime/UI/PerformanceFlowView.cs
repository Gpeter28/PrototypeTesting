using global::System;
using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.PerformanceSystem
{
    public sealed class PerformanceFlowView : VisualElement
    {
        private readonly PerformanceEditorPanel editor;
        private readonly ScrollView chart;
        private readonly Foldout details;
        private readonly Label selection;
        private readonly FloatField start;
        private readonly FloatField end;
        private readonly Vector3Field fromPosition;
        private readonly Vector3Field fromAngles;
        private readonly Vector3Field toPosition;
        private readonly Vector3Field toAngles;
        private readonly Dictionary<VisualElement, PerformanceSegment> cards = new Dictionary<VisualElement, PerformanceSegment>();
        private List<PerformanceSegment> segments = new List<PerformanceSegment>();
        private PerformanceSegment selected;
        private string fingerprint;

        public PerformanceFlowView(PerformanceEditorPanel owner)
        {
            editor = owner;
            name = "performance-flow";
            AddToClassList("performance-flow");
            Label heading = new Label("演出流程表  ·  同一行同时开始，向下按时间推进");
            heading.AddToClassList("flow-heading");
            Add(heading);
            Label legend = new Label("世界坐标 (X, Y, Z) / 角度 (X, Y, Z)°  ·  蓝色：移动  /  金色：转向  /  灰色：保持  ·  点击演出段编辑");
            legend.AddToClassList("performance-help");
            Add(legend);
            chart = new ScrollView(ScrollViewMode.VerticalAndHorizontal)
            {
                name = "flow-chart"
            };
            chart.AddToClassList("flow-chart");
            Add(chart);
            details = new Foldout
            {
                text = "分段编辑 · 点击上方演出段",
                value = false,
                name = "flow-details"
            };
            details.AddToClassList("flow-details");
            Add(details);
            selection = new Label("选择一个演出段，直接编辑两个端点；保持段可定位后录制新关键帧。");
            selection.AddToClassList("performance-help");
            details.Add(selection);
            VisualElement times = Row(details);
            start = Seconds(times, "起点秒", "flow-start");
            end = Seconds(times, "终点秒", "flow-end");
            ButtonTo(times, "场景查看起点", () => Jump(false));
            ButtonTo(times, "场景查看终点", () => Jump(true));
            VisualElement from = Row(details);
            fromPosition = Vector(from, "起点位置", "flow-from-position");
            fromAngles = Vector(from, "起点角度", "flow-from-angles");
            VisualElement to = Row(details);
            toPosition = Vector(to, "终点位置", "flow-to-position");
            toAngles = Vector(to, "终点角度", "flow-to-angles");
            VisualElement apply = Row(details);
            ButtonTo(apply, "应用此段修改", Apply).AddToClassList("primary");
            ButtonTo(apply, "撤回未应用输入", LoadDraft);
            Label shared = new Label("端点与相邻段共用，应用后相邻段同步更新。场景摆位后仍需点击下方「记录当前姿态」。");
            shared.AddToClassList("performance-help");
            details.Add(shared);
        }

        public void Refresh()
        {
            PerformanceSequence sequence = editor.Director.EditableSequence;
            // Rebuild only when authored data changes, never on every playback tick.
            string current = GetFingerprint(sequence);
            if (current != fingerprint)
            {
                fingerprint = current;
                Rebuild(sequence);
            }
            foreach (KeyValuePair<VisualElement, PerformanceSegment> card in cards)
            {
                PerformanceSegment segment = card.Value;
                bool active = editor.Director.IsPreviewing && editor.Director.TimeSeconds >= segment.Start && editor.Director.TimeSeconds < segment.End;
                card.Key.EnableInClassList("flow-active", active);
                card.Key.EnableInClassList("flow-selected", selected != null && segment.Track == selected.Track && segment.From == selected.From && segment.To == selected.To && segment.IsHold == selected.IsHold);
            }
        }

        private void Rebuild(PerformanceSequence sequence)
        {
            Vector2 scroll = chart.scrollOffset;
            segments = PerformanceSegment.Build(sequence);
            if (selected != null)
            {
                PerformanceSegment previous = selected;
                selected = segments.Find(segment => segment.Track == previous.Track && segment.From == previous.From && segment.To == previous.To && !segment.IsHold);
                if (selected == null)
                {
                    details.value = false;
                    details.text = "分段编辑 · 数据已更新，请重新选择";
                }
                else
                {
                    LoadDraft();
                }
            }
            chart.Clear();
            cards.Clear();
            VisualElement table = new VisualElement();
            table.AddToClassList("flow-table");
            chart.Add(table);
            VisualElement header = ChartRow(table, "时间");
            header.AddToClassList("flow-header");
            for (int index = 0; index < sequence.Tracks.Count; index++)
            {
                int captured = index;
                PoseTrack track = sequence.Tracks[index];
                Transform target = editor.Director.GetTarget(track.BindingId);
                string kind = target != null && target.GetComponent<Camera>() != null ? "镜头" : "对象";
                Button column = ButtonTo(header, kind + "  /  " + track.BindingId, () => editor.SelectTrack(captured));
                column.AddToClassList("flow-column");
                column.tooltip = target == null ? "未绑定场景对象" : target.name;
            }
            VisualElement initial = ChartRow(table, "0 s\n初始状态");
            for (int index = 0; index < sequence.Tracks.Count; index++)
            {
                AddPoseCell(initial, index, 0f);
            }
            SortedSet<float> times = new SortedSet<float>();
            foreach (PerformanceSegment segment in segments)
            {
                times.Add(segment.Start);
            }
            foreach (float seconds in times)
            {
                VisualElement row = ChartRow(table, SecondsText(seconds) + "\n开始 / 继续");
                for (int index = 0; index < sequence.Tracks.Count; index++)
                {
                    int trackIndex = index;
                    PerformanceSegment segment = segments.Find(item => item.TrackIndex == trackIndex && item.Start <= seconds && item.End > seconds);
                    AddSegmentCell(row, segment, seconds);
                }
            }
            VisualElement final = ChartRow(table, SecondsText(sequence.Duration) + "\n结束状态");
            for (int index = 0; index < sequence.Tracks.Count; index++)
            {
                AddPoseCell(final, index, sequence.Duration);
            }
            if (sequence.Tracks.Count == 0)
            {
                table.Add(new Label("尚无演出对象，请使用下方「添加绑定轨道」。"));
            }
            chart.scrollOffset = scroll;
        }

        private void AddPoseCell(VisualElement row, int index, float seconds)
        {
            PoseTrack track = editor.Director.EditableSequence.Tracks[index];
            bool valid = track.Evaluate(seconds, out Pose pose);
            string text = valid ? "位置  " + Coordinates(pose.position) + "\n角度  " + Coordinates(pose.rotation.eulerAngles) + "°\n点击定位 / 摆位" : "暂无关键帧\n点击选择对象后录制";
            Button cell = ButtonTo(row, text, () =>
            {
                editor.SelectTrack(index);
                editor.SelectedKey = track.FindKey(seconds);
                editor.Seek(seconds);
            });
            cell.AddToClassList("flow-column");
            cell.AddToClassList("flow-pose-cell");
        }

        private void AddSegmentCell(VisualElement row, PerformanceSegment segment, float seconds)
        {
            if (segment == null)
            {
                Label empty = new Label("—  暂无演出");
                empty.AddToClassList("flow-column");
                row.Add(empty);
                return;
            }
            bool continuation = seconds > segment.Start;
            string text = (continuation ? "继续执行  " : "") + segment.ActionName + "\n" + SecondsText(segment.Start) + " → " + SecondsText(segment.End);
            if (continuation)
            {
                text += "\n沿用上方演出段\n点击查看完整起止姿态";
            }
            else
            {
                text += "  /  " + (segment.End - segment.Start).ToString("0.###") + " 秒\n位置  " + Coordinates(segment.From.Position);
                text += "\n    →  " + Coordinates(segment.To.Position);
                text += "\n角度  " + Coordinates(segment.From.EulerAngles) + "°";
                text += "\n    →  " + Coordinates(segment.To.EulerAngles) + "°";
                text += segment.IsHold ? "\n端点保持 · 点击定位" : (segment.Track.SmoothInterpolation ? "\n平滑插值 · 点击编辑" : "\n线性插值 · 点击编辑");
            }
            Button card = ButtonTo(row, text, () => Select(segment, seconds));
            card.AddToClassList("flow-column");
            card.AddToClassList("flow-card");
            card.AddToClassList(segment.ActionName.Contains("移动") ? "flow-move" : (segment.ActionName == "转向" ? "flow-turn" : "flow-hold"));
            card.EnableInClassList("flow-continuation", continuation);
            card.name = "flow-segment-" + segment.TrackIndex + "-" + seconds.ToString("0.###");
            cards.Add(card, segment);
        }

        private void Select(PerformanceSegment segment, float seconds)
        {
            editor.SelectTrack(segment.TrackIndex);
            editor.SelectedKey = segment.From;
            editor.Seek(seconds);
            selected = segment.IsHold ? null : segment;
            details.value = selected != null;
            if (selected != null)
            {
                LoadDraft();
            }
            else
            {
                editor.ShowMessage("此段保持端点姿态。定位所需秒数、摆位并记录，即可拆出新的演出段。");
            }
            Refresh();
        }

        private void LoadDraft()
        {
            if (selected == null)
            {
                return;
            }
            details.text = "分段编辑 / " + selected.Track.BindingId + " / " + SecondsText(selected.Start) + " → " + SecondsText(selected.End);
            selection.text = selected.ActionName + " · 修改输入后点击「应用此段修改」写入演出。";
            start.SetValueWithoutNotify(selected.From.Time);
            end.SetValueWithoutNotify(selected.To.Time);
            fromPosition.SetValueWithoutNotify(selected.From.Position);
            fromAngles.SetValueWithoutNotify(selected.From.EulerAngles);
            toPosition.SetValueWithoutNotify(selected.To.Position);
            toAngles.SetValueWithoutNotify(selected.To.EulerAngles);
        }

        private void Apply()
        {
            if (selected == null)
            {
                return;
            }
            try
            {
                editor.SelectTrack(selected.TrackIndex);
                selected.Apply(editor.Director.EditableSequence, start.value, end.value, fromPosition.value, fromAngles.value, toPosition.value, toAngles.value, () => editor.BeforeEdit("Edit performance segment"));
                float destination = selected.To.Time;
                editor.SelectedKey = selected.To;
                editor.AfterEdit();
                editor.Seek(destination);
                editor.ShowMessage("演出段已更新，相邻段与简约时间轴已同步；可使用保存持久化。");
            }
            catch (Exception exception)
            {
                editor.ShowMessage(exception.Message);
            }
        }

        private void Jump(bool toEnd)
        {
            if (selected == null)
            {
                return;
            }
            editor.SelectTrack(selected.TrackIndex);
            editor.SelectedKey = toEnd ? selected.To : selected.From;
            editor.Seek(editor.SelectedKey.Time);
        }

        private static VisualElement ChartRow(VisualElement parent, string title)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("flow-chart-row");
            Label time = new Label(title);
            time.AddToClassList("flow-time-cell");
            row.Add(time);
            parent.Add(row);
            return row;
        }

        private static VisualElement Row(VisualElement parent)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("performance-row");
            parent.Add(row);
            return row;
        }

        private static Button ButtonTo(VisualElement parent, string text, Action action)
        {
            Button button = new Button(action)
            {
                text = text
            };
            parent.Add(button);
            return button;
        }

        private static FloatField Seconds(VisualElement parent, string label, string elementName)
        {
            FloatField field = new FloatField(label)
            {
                name = elementName,
                isDelayed = true
            };
            field.AddToClassList("performance-time");
            parent.Add(field);
            return field;
        }

        private static Vector3Field Vector(VisualElement parent, string label, string elementName)
        {
            Vector3Field field = new Vector3Field(label)
            {
                name = elementName
            };
            field.AddToClassList("performance-pose");
            parent.Add(field);
            return field;
        }

        private static string Coordinates(Vector3 value)
        {
            return "(" + value.x.ToString("0.###") + ", " + value.y.ToString("0.###") + ", " + value.z.ToString("0.###") + ")";
        }

        private static string SecondsText(float value)
        {
            return value.ToString("0.###") + " s";
        }

        private string GetFingerprint(PerformanceSequence sequence)
        {
            // Include object identity so an undo/import with equal values also invalidates key references.
            global::System.Text.StringBuilder builder = new global::System.Text.StringBuilder();
            builder.Append(sequence.Duration).Append('|');
            foreach (PoseTrack track in sequence.Tracks)
            {
                builder.Append(track.GetHashCode()).Append(track.BindingId).Append(track.SmoothInterpolation);
                Transform target = editor.Director.GetTarget(track.BindingId);
                builder.Append(target == null ? 0 : target.GetHashCode());
                foreach (PoseKeyframe key in track.Keys)
                {
                    builder.Append(key.GetHashCode()).Append(':').Append(key.Time).Append(':');
                    builder.Append(key.Position.x).Append(',').Append(key.Position.y).Append(',').Append(key.Position.z).Append(':');
                    builder.Append(key.EulerAngles.x).Append(',').Append(key.EulerAngles.y).Append(',').Append(key.EulerAngles.z).Append(';');
                }
            }
            return builder.ToString();
        }
    }
}
