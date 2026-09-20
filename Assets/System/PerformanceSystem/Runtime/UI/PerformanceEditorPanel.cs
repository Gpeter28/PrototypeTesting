using global::System;
using global::System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.PerformanceSystem
{
    public sealed class PerformanceEditorPanel : VisualElement
    {
        private readonly FloatField time;
        private readonly FloatField duration;
        private readonly FloatField snap;
        private readonly Slider scrubber;
        private readonly Vector3Field position;
        private readonly Vector3Field rotation;
        private readonly Label status;
        private readonly ScrollView tracks;
        private readonly List<PerformanceTrackStrip> strips = new List<PerformanceTrackStrip>();
        private readonly Toggle smooth;
        private readonly Button play;
        private readonly PerformanceFlowView flow;
        private readonly ScrollView body;
        private readonly Label selectedObject;
        private int trackCount = -1;

        public override VisualElement contentContainer
        {
            get
            {
                return body == null ? base.contentContainer : body.contentContainer;
            }
        }

        public PerformanceDirector Director { get; }
        public int SelectedTrackIndex { get; private set; }
        public PoseKeyframe SelectedKey { get; set; }
        public Action<string> BeforeModification { get; set; }
        public Action AfterModification { get; set; }
        public Action<Transform> TargetSelected { get; set; }
        public Action SaveRequested { get; set; }
        public Action LoadRequested { get; set; }

        public PoseTrack SelectedTrack
        {
            get
            {
                PerformanceSequence sequence = Director == null ? null : Director.EditableSequence;
                if (sequence == null || SelectedTrackIndex < 0 || SelectedTrackIndex >= sequence.Tracks.Count)
                {
                    return null;
                }
                return sequence.Tracks[SelectedTrackIndex];
            }
        }

        public PerformanceEditorPanel(PerformanceDirector director, StyleSheet stylesheet)
        {
            Director = director;
            body = new ScrollView(ScrollViewMode.Vertical);
            body.AddToClassList("performance-body");
            hierarchy.Add(body);
            AddToClassList("performance-editor");
            if (stylesheet != null)
            {
                styleSheets.Add(stylesheet);
            }
            Label title = new Label("演出编排  /  PERFORMANCE BOARD");
            title.AddToClassList("performance-title");
            Add(title);
            VisualElement transport = Row();
            play = AddButton(transport, "播放", () =>
            {
                if (Director.IsPlaying)
                {
                    Director.Pause();
                }
                else
                {
                    Director.Play();
                }
            });
            play.AddToClassList("primary");
            AddButton(transport, "恢复场景", () =>
            {
                Director.EndPreview();
            });
            time = new FloatField("秒")
            {
                isDelayed = true
            };
            time.AddToClassList("performance-time");
            time.RegisterValueChangedCallback(evt =>
            {
                Seek(evt.newValue);
            });
            transport.Add(time);
            duration = new FloatField("总时长")
            {
                isDelayed = true
            };
            duration.AddToClassList("performance-time");
            duration.RegisterValueChangedCallback(evt =>
            {
                Execute(() =>
                {
                    BeforeEdit("Change duration");
                    Director.EditableSequence.Duration = Mathf.Max(Director.EditableSequence.LastKeyTime(), PerformanceSequence.IsFinite(evt.newValue) ? evt.newValue : 10f);
                    AfterEdit();
                });
            });
            transport.Add(duration);
            snap = new FloatField("吸附秒")
            {
                value = 0.1f,
                isDelayed = true
            };
            snap.AddToClassList("performance-time");
            transport.Add(snap);
            VisualElement seekRow = Row();
            scrubber = new Slider(0f, 10f);
            scrubber.AddToClassList("performance-scrubber");
            scrubber.RegisterValueChangedCallback(evt =>
            {
                Seek(SnapTime(evt.newValue));
            });
            seekRow.Add(scrubber);
            flow = new PerformanceFlowView(this);
            Add(flow);
            Foldout timeline = new Foldout
            {
                text = "简约 Timeline · 展开调整关键帧时间",
                value = false
            };
            timeline.AddToClassList("performance-timeline-foldout");
            Add(timeline);
            PerformanceTrackStrip ruler = new PerformanceTrackStrip(this, -1);
            timeline.Add(ruler);
            strips.Add(ruler);
            tracks = new ScrollView(ScrollViewMode.Vertical);
            tracks.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            tracks.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            tracks.AddToClassList("performance-tracks");
            timeline.Add(tracks);
            VisualElement actions = Row();
            AddButton(actions, "记录当前姿态 K", Record).AddToClassList("record");
            AddButton(actions, "删除关键帧", DeleteKey);
            AddButton(actions, "添加绑定轨道", AddBoundTrack);
            AddButton(actions, "移除轨道", RemoveTrack);
            AddButton(actions, "保存", () =>
            {
                SaveRequested?.Invoke();
            });
            AddButton(actions, "重新载入", () =>
            {
                LoadRequested?.Invoke();
                RebuildTracks();
            });
            smooth = new Toggle("平滑插值");
            smooth.RegisterValueChangedCallback(evt =>
            {
                if (SelectedTrack != null)
                {
                    BeforeEdit("Change interpolation");
                    SelectedTrack.SmoothInterpolation = evt.newValue;
                    AfterEdit();
                    Seek(Director.TimeSeconds);
                }
            });
            actions.Add(smooth);
            selectedObject = new Label();
            selectedObject.AddToClassList("performance-help");
            Add(selectedObject);
            VisualElement poses = Row();
            position = new Vector3Field("世界位置");
            position.AddToClassList("performance-pose");
            position.RegisterValueChangedCallback(evt =>
            {
                EditPose(evt.newValue, rotation.value);
            });
            poses.Add(position);
            rotation = new Vector3Field("旋转角度");
            rotation.AddToClassList("performance-pose");
            rotation.RegisterValueChangedCallback(evt =>
            {
                EditPose(position.value, evt.newValue);
            });
            poses.Add(rotation);
            status = new Label();
            status.AddToClassList("performance-status");
            Add(status);
            Label help = new Label("先选流程表中的演出段，直接编辑起止姿态；也可跳到某秒，在 Scene 手柄或上方坐标中摆位后录制。Timeline 可展开精调。");
            help.AddToClassList("performance-help");
            Add(help);
            RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.K && evt.target == this)
                {
                    Record();
                    evt.StopPropagation();
                }
            });
            focusable = true;
            RebuildTracks();
            Refresh();
        }

        public void SelectTrack(int index)
        {
            SelectedTrackIndex = index;
            SelectedKey = null;
            Transform target = SelectedTrack == null ? null : Director.GetTarget(SelectedTrack.BindingId);
            TargetSelected?.Invoke(target);
            Refresh();
        }

        public float SnapTime(float seconds)
        {
            float step = snap.value;
            if (PerformanceSequence.IsFinite(step) && step > 0f)
            {
                seconds = Mathf.Round(seconds / step) * step;
            }
            return Mathf.Clamp(seconds, 0f, Director.EditableSequence.Duration);
        }

        public void Seek(float seconds)
        {
            Execute(() =>
            {
                Director.Pause();
                Director.Seek(seconds);
                Refresh();
            });
        }

        public void BeforeEdit(string label)
        {
            Director.Pause();
            BeforeModification?.Invoke(label);
        }

        public void AfterEdit()
        {
            AfterModification?.Invoke();
            Director.NotifyChanged();
            Refresh();
        }

        public void Record()
        {
            Execute(() =>
            {
                if (SelectedTrack == null)
                {
                    throw new InvalidOperationException("请先选择轨道。");
                }
                BeforeEdit("Record pose keyframe");
                SelectedKey = Director.RecordKey(SelectedTrack.BindingId);
                AfterEdit();
                ShowMessage("已记录 " + SelectedTrack.BindingId + " @ " + Director.TimeSeconds.ToString("0.00") + " s");
            });
        }

        private void DeleteKey()
        {
            if (SelectedTrack == null)
            {
                return;
            }
            BeforeEdit("Delete keyframe");
            PoseKeyframe key = SelectedKey ?? SelectedTrack.FindKey(Director.TimeSeconds);
            SelectedTrack.Keys.Remove(key);
            SelectedKey = null;
            AfterEdit();
            Seek(Director.TimeSeconds);
        }

        private void AddBoundTrack()
        {
            Director.EndPreview();
            foreach (PerformanceBinding binding in Director.Bindings)
            {
                if (binding != null && binding.Target != null && !Director.EditableSequence.Tracks.Exists(track => track.BindingId == binding.Id))
                {
                    BeforeEdit("Add pose track");
                    PoseTrack track = new PoseTrack
                    {
                        BindingId = binding.Id
                    };
                    track.Record(0f, binding.Target);
                    Director.EditableSequence.Tracks.Add(track);
                    RebuildTracks();
                    SelectTrack(Director.EditableSequence.Tracks.Count - 1);
                    AfterEdit();
                    return;
                }
            }
            ShowMessage("没有未使用的绑定。请先在 Director 的 Bindings 添加角色或摄像机 Transform。");
        }

        private void RemoveTrack()
        {
            if (SelectedTrack == null)
            {
                return;
            }
            Director.EndPreview();
            BeforeEdit("Remove pose track");
            Director.EditableSequence.Tracks.RemoveAt(SelectedTrackIndex);
            SelectedTrackIndex = 0;
            SelectedKey = null;
            RebuildTracks();
            AfterEdit();
        }

        private void EditPose(Vector3 value, Vector3 angles)
        {
            Execute(() =>
            {
                if (SelectedTrack == null)
                {
                    return;
                }
                Director.SetTargetPose(SelectedTrack.BindingId, value, angles);
                ShowMessage("姿态已调整，点击「记录当前姿态」写入关键帧。");
            });
        }

        public void RebuildTracks()
        {
            if (tracks == null || Director == null || Director.EditableSequence == null)
            {
                return;
            }
            tracks.Clear();
            strips.RemoveRange(1, strips.Count - 1);
            trackCount = Director.EditableSequence.Tracks.Count;
            for (int i = 0; i < trackCount; i++)
            {
                PerformanceTrackStrip strip = new PerformanceTrackStrip(this, i);
                tracks.Add(strip);
                strips.Add(strip);
            }
        }

        public void Refresh()
        {
            if (Director == null || Director.EditableSequence == null)
            {
                return;
            }
            if (trackCount != Director.EditableSequence.Tracks.Count)
            {
                RebuildTracks();
            }
            time.SetValueWithoutNotify(Director.TimeSeconds);
            duration.SetValueWithoutNotify(Director.EditableSequence.Duration);
            scrubber.highValue = Director.EditableSequence.Duration;
            scrubber.SetValueWithoutNotify(Director.TimeSeconds);
            play.text = Director.IsPlaying ? "暂停" : "播放";
            PoseTrack track = SelectedTrack;
            selectedObject.text = "当前摆位对象：" + (track == null ? "未选择" : track.BindingId) + "  /  " + Director.TimeSeconds.ToString("0.###") + " s · 下方坐标为场景姿态，修改后需录制";
            Transform target = track == null ? null : Director.GetTarget(track.BindingId);
            position.SetEnabled(target != null && !Director.IsPlaying);
            rotation.SetEnabled(target != null && !Director.IsPlaying);
            if (target != null)
            {
                // Do not overwrite a text field while the user is typing into it.
                if (panel == null || !position.Contains(panel.focusController.focusedElement as VisualElement))
                {
                    position.SetValueWithoutNotify(target.position);
                }
                if (panel == null || !rotation.Contains(panel.focusController.focusedElement as VisualElement))
                {
                    rotation.SetValueWithoutNotify(target.eulerAngles);
                }
                smooth.SetValueWithoutNotify(track.SmoothInterpolation);
            }
            foreach (PerformanceTrackStrip strip in strips)
            {
                strip.MarkDirtyRepaint();
            }
            flow.Refresh();
        }

        public void ShowMessage(string message)
        {
            status.text = message;
        }

        private void Execute(Action action)
        {
            try
            {
                action();
                Refresh();
            }
            catch (Exception exception)
            {
                ShowMessage(exception.Message);
            }
        }

        private VisualElement Row()
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("performance-row");
            Add(row);
            return row;
        }

        private Button AddButton(VisualElement row, string label, Action action)
        {
            Button button = new Button(() =>
            {
                Execute(action);
            })
            {
                text = label
            };
            row.Add(button);
            return button;
        }
    }
}
