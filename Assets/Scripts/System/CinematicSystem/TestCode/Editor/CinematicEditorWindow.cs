using global::System;
using Peter28.System.SkillSystem;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.CinematicSystem
{
    public sealed class CinematicEditorWindow : EditorWindow
    {
        public const string StylePath = "Assets/Scripts/System/CinematicSystem/Runtime/UI/CinematicEditor.uss";
        [SerializeField] private CinematicDirector director;
        [SerializeField] private SkillDefinition alignmentSkill;
        [SerializeField] private float skillStartSeconds;
        private CinematicEditorPanel editor;
        private double lastTime;
        private bool oldToolsHidden;

        [MenuItem("Peter28/Cinematic/Cinematic Board")]
        [MenuItem("Peter28/Cinematic/Timeline Editor")]
        public static void Open()
        {
            CinematicEditorWindow window = GetWindow<CinematicEditorWindow>();
            window.titleContent = new GUIContent("演出编排 Cinematic");
            window.minSize = new Vector2(760f, 600f);
            window.Show();
        }

        public static void Open(CinematicDirector value)
        {
            Open();
            CinematicEditorWindow window = GetWindow<CinematicEditorWindow>();
            window.Bind(value);
            window.Focus();
        }

        public void CreateGUI()
        {
            editor = null;
            rootVisualElement.Clear();
            ObjectField field = new ObjectField("Scene Director")
            {
                objectType = typeof(CinematicDirector),
                allowSceneObjects = true,
                value = director
            };
            field.RegisterValueChangedCallback(evt =>
            {
                Bind(evt.newValue as CinematicDirector);
            });
            rootVisualElement.Add(field);
            Button find = new Button(() =>
            {
                Bind(FindAnyObjectByType<CinematicDirector>());
            })
            {
                text = "使用场景中的 Director"
            };
            rootVisualElement.Add(find);
            if (director == null)
            {
                rootVisualElement.Add(new HelpBox("先打开 CinematicDemo，或在场景中新建 CinematicDirector 并设置 Sequence、Bindings。", HelpBoxMessageType.Info));
                return;
            }
            ObjectField sequence = new ObjectField("Sequence")
            {
                objectType = typeof(CinematicSequence),
                allowSceneObjects = false,
                value = director.Sequence
            };
            sequence.RegisterValueChangedCallback(evt =>
            {
                director.EndPreview();
                Undo.RecordObject(director, "Assign sequence");
                director.Sequence = evt.newValue as CinematicSequence;
                EditorUtility.SetDirty(director);
                CreateGUI();
            });
            rootVisualElement.Add(sequence);
            if (director.Sequence == null)
            {
                return;
            }
            editor = new CinematicEditorPanel(director, AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath));
            editor.BeforeModification = label =>
            {
                Undo.RegisterCompleteObjectUndo(director.EditableSequence, label);
            };
            editor.AfterModification = () =>
            {
                EditorUtility.SetDirty(director.EditableSequence);
            };
            editor.TargetSelected = target =>
            {
                if (target != null)
                {
                    Selection.activeGameObject = target.gameObject;
                }
                SceneView.RepaintAll();
            };
            editor.SaveRequested = Save;
            editor.LoadRequested = Load;
            rootVisualElement.Add(CreateSkillAlignment());
            rootVisualElement.Add(editor);
            editor.ShowMessage("Scene 使用 W/E 手柄调整位置/旋转；点击记录写入当前秒。保存只写入演出资源，预览姿态会还原。");
        }

        private Foldout CreateSkillAlignment()
        {
            var foldout = new Foldout
            {
                text = "技能命中帧对齐",
                value = false,
                viewDataKey = "cinematic-skill-alignment"
            };
            var skill = new ObjectField("技能资源")
            {
                objectType = typeof(SkillDefinition),
                allowSceneObjects = false,
                value = alignmentSkill
            };
            var start = new FloatField("起招时间（秒）")
            {
                value = skillStartSeconds
            };
            var choose = new Button(ChooseHitFrame)
            {
                text = "选择命中帧并定位…"
            };
            choose.SetEnabled(alignmentSkill != null);
            skill.RegisterValueChangedCallback(evt =>
            {
                alignmentSkill = evt.newValue as SkillDefinition;
                choose.SetEnabled(alignmentSkill != null);
            });
            start.RegisterValueChangedCallback(evt =>
            {
                skillStartSeconds = float.IsFinite(evt.newValue) ? Mathf.Max(0f, evt.newValue) : 0f;
                start.SetValueWithoutNotify(skillStartSeconds);
            });
            foldout.Add(skill);
            foldout.Add(start);
            foldout.Add(choose);
            return foldout;
        }

        private void ChooseHitFrame()
        {
            if (alignmentSkill == null || editor == null)
            {
                return;
            }
            var menu = new GenericMenu();
            var hits = alignmentSkill.Hits;
            if (hits == null || hits.Count == 0)
            {
                menu.AddDisabledItem(new GUIContent("这个技能还没有命中帧"));
            }
            else
            {
                for (int i = 0; i < hits.Count; i++)
                {
                    SkillHitFrame hit = hits[i];
                    if (hit == null)
                    {
                        menu.AddDisabledItem(new GUIContent($"标记 {i + 1}（空）"));
                        continue;
                    }
                    string label = $"标记 {i + 1} · 第 {hit.Frame} 帧";
                    if (!TryGetHitTime(alignmentSkill, hit, skillStartSeconds, director.EditableSequence.Duration, out float seconds))
                    {
                        menu.AddDisabledItem(new GUIContent(label + "（超出范围）"));
                        continue;
                    }
                    menu.AddItem(new GUIContent($"{label} → {seconds:0.###} 秒"), false, () =>
                    {
                        editor.Seek(seconds);
                        SceneView.RepaintAll();
                    });
                }
            }
            menu.ShowAsContext();
        }

        internal static bool TryGetHitTime(SkillDefinition skill, SkillHitFrame hit, float start, float duration, out float seconds)
        {
            seconds = 0f;
            if (skill == null || hit == null || skill.FramesPerSecond < 1 || hit.Frame < 0 || hit.Frame >= skill.TotalFrames ||
                !float.IsFinite(start) || !float.IsFinite(duration) || start < 0f)
            {
                return false;
            }
            seconds = start + hit.Frame / (float)skill.FramesPerSecond;
            return seconds <= duration;
        }

        public void Bind(CinematicDirector value)
        {
            if (director != null && director != value)
            {
                director.EndPreview();
            }
            director = value;
            CreateGUI();
        }

        private void OnEnable()
        {
            oldToolsHidden = Tools.hidden;
            lastTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += EditorTick;
            SceneView.duringSceneGui += SceneGUI;
            Undo.undoRedoPerformed += UndoRedo;
            AssemblyReloadEvents.beforeAssemblyReload += Restore;
            EditorApplication.playModeStateChanged += PlayModeChanged;
        }

        private void OnDisable()
        {
            Restore();
            EditorApplication.update -= EditorTick;
            SceneView.duringSceneGui -= SceneGUI;
            Undo.undoRedoPerformed -= UndoRedo;
            AssemblyReloadEvents.beforeAssemblyReload -= Restore;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            Tools.hidden = oldToolsHidden;
        }

        private void Restore()
        {
            if (director != null)
            {
                director.EndPreview();
            }
        }

        private void PlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode)
            {
                Restore();
            }
        }

        private void EditorTick()
        {
            double now = EditorApplication.timeSinceStartup;
            float delta = (float)(now - lastTime);
            lastTime = now;
            if (director == null)
            {
                return;
            }
            if (!Application.isPlaying && director.IsPlaying)
            {
                try
                {
                    director.Tick(delta);
                }
                catch (Exception exception)
                {
                    director.EndPreview();
                    editor?.ShowMessage(exception.Message);
                }
                SceneView.RepaintAll();
                EditorApplication.QueuePlayerLoopUpdate();
            }
            editor?.Refresh();
            if (director.IsPreviewing)
            {
                SceneView.RepaintAll();
                EditorApplication.QueuePlayerLoopUpdate();
            }
        }

        private void UndoRedo()
        {
            if (director != null && director.IsPreviewing)
            {
                director.Seek(director.TimeSeconds);
            }
            editor?.RebuildTracks();
            editor?.Refresh();
            SceneView.RepaintAll();
        }

        private void SceneGUI(SceneView scene)
        {
            if (director == null || editor == null || editor.SelectedTrack == null || director.IsPlaying)
            {
                Tools.hidden = oldToolsHidden;
                return;
            }
            Transform target = director.GetTarget(editor.SelectedTrack.BindingId);
            if (target == null || Selection.activeTransform != target)
            {
                Tools.hidden = oldToolsHidden;
                return;
            }
            Tools.hidden = true;
            EditorGUI.BeginChangeCheck();
            Vector3 position = target.position;
            Quaternion rotation = target.rotation;
            if (Tools.current == Tool.Rotate)
            {
                rotation = Handles.RotationHandle(rotation, position);
            }
            else
            {
                position = Handles.PositionHandle(position, Tools.pivotRotation == PivotRotation.Local ? rotation : Quaternion.identity);
            }
            if (EditorGUI.EndChangeCheck())
            {
                try
                {
                    director.SetTargetPose(editor.SelectedTrack.BindingId, position, rotation.eulerAngles);
                    editor.Refresh();
                    editor.ShowMessage("场景姿态已调整，请记录关键帧。");
                }
                catch (Exception exception)
                {
                    editor.ShowMessage(exception.Message);
                }
            }
            Handles.Label(target.position + Vector3.up, editor.SelectedTrack.BindingId + "  @ " + director.TimeSeconds.ToString("0.00") + " s");
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.K)
            {
                editor.Record();
                Event.current.Use();
            }
        }

        public void Save()
        {
            if (director == null || director.Sequence == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                Undo.RecordObject(director.Sequence, "Save runtime performance");
                // Copy only authored data; preserve source asset name and hide flags.
                director.Sequence.Duration = director.EditableSequence.Duration;
                director.Sequence.Tracks = JsonUtility.FromJson<CinematicSequenceData>(JsonUtility.ToJson(director.EditableSequence)).Tracks;
            }
            EditorUtility.SetDirty(director.Sequence);
            director.EndPreview();
            AssetDatabase.SaveAssetIfDirty(director.Sequence);
            editor?.ShowMessage("已保存资源：" + AssetDatabase.GetAssetPath(director.Sequence));
        }

        private void Load()
        {
            string path = EditorUtility.OpenFilePanel("Load runtime performance JSON", Application.persistentDataPath, "json");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            director.EndPreview();
            Undo.RegisterCompleteObjectUndo(director.EditableSequence, "Import performance JSON");
            CinematicStorage.Load(director.EditableSequence, path);
            EditorUtility.SetDirty(director.EditableSequence);
            director.Seek(0f);
        }
    }
}
