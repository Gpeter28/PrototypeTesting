using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Peter28.System.SkillSystem
{
    public sealed class SkillEditorWindow : EditorWindow
    {
        [SerializeField] private SkillDefinition skill;
        [SerializeField] private GameObject previewPrefab;
        [SerializeField] private int frame;
        [SerializeField] private bool flat = true;
        private SerializedObject serializedSkill;
        private SerializedProperty hits;
        private SkillModelPreview preview;
        private Vector2 scroll;
        private bool playing;
        private double playbackStart;

        [MenuItem("Tools/Peter28/Skills/Skill Editor")]
        public static void Open()
        {
            SkillEditorWindow window = GetWindow<SkillEditorWindow>("技能编辑器");
            window.minSize = new Vector2(450f, 350f);
            if (Selection.activeObject is SkillDefinition selected)
            {
                window.SelectSkill(selected);
            }
            window.Show();
        }

        [OnOpenAsset]
        private static bool OnOpenAsset(EntityId entityId, int line)
        {
            if (!(EditorUtility.EntityIdToObject(entityId) is SkillDefinition selected))
            {
                return false;
            }
            var window = GetWindow<SkillEditorWindow>("技能编辑器");
            window.minSize = new Vector2(450f, 350f);
            window.SelectSkill(selected);
            window.Show();
            return true;
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += OnUndo;
            EditorApplication.update += TickPreview;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndo;
            EditorApplication.update -= TickPreview;
            ReleasePreview();
            serializedSkill?.Dispose();
            serializedSkill = null;
            hits = null;
        }

        private void OnUndo()
        {
            playing = false;
            Repaint();
        }

        private void ReleasePreview()
        {
            playing = false;
            preview?.Dispose();
            preview = null;
        }

        private void SelectSkill(SkillDefinition value)
        {
            ReleasePreview();
            skill = value;
            serializedSkill?.Dispose();
            serializedSkill = null;
            hits = null;
            frame = 0;
            scroll = Vector2.zero;
            Repaint();
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                SkillDefinition next = (SkillDefinition)EditorGUILayout.ObjectField(skill, typeof(SkillDefinition), false);
                if (next != skill)
                {
                    SelectSkill(next);
                }
                if (GUILayout.Button("新建技能", EditorStyles.toolbarButton, GUILayout.Width(80f)))
                {
                    CreateSkill();
                }
                using (new EditorGUI.DisabledScope(skill == null))
                {
                    if (GUILayout.Button("保存", EditorStyles.toolbarButton, GUILayout.Width(54f)))
                    {
                        GUI.FocusControl(null);
                        AssetDatabase.SaveAssetIfDirty(skill);
                    }
                }
            }
            if (skill == null)
            {
                EditorGUILayout.HelpBox("新建技能，或将已有技能资产拖入上方选择框。", MessageType.Info);
                return;
            }
            if (serializedSkill == null)
            {
                serializedSkill = new SerializedObject(skill);
                hits = serializedSkill.FindProperty(nameof(SkillDefinition.Hits));
            }
            serializedSkill.Update();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.Space();
            DrawDefinition();
            int count = Mathf.Max(1, serializedSkill.FindProperty(nameof(SkillDefinition.TotalFrames)).intValue);
            frame = Mathf.Clamp(frame, 0, count - 1);
            DrawRuler(count);
            DrawTransport(count);
            DrawHits(count);
            serializedSkill.ApplyModifiedProperties();
            DrawPreview();
            EditorGUILayout.EndScrollView();
        }

        private void CreateSkill()
        {
            string path = EditorUtility.SaveFilePanelInProject("新建技能", "NewSkill", "asset", "选择技能资产的保存位置");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
            {
                EditorUtility.DisplayDialog("新建技能", "这个路径已有资产，请选择新的文件名。", "确定");
                return;
            }
            SkillDefinition created = CreateSkillAsset(path);
            SelectSkill(created);
            Selection.activeObject = created;
            EditorGUIUtility.PingObject(created);
        }

        internal static SkillDefinition CreateSkillAsset(string path)
        {
            SkillDefinition created = CreateInstance<SkillDefinition>();
            created.DisplayName = global::System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(created, path);
            AssetDatabase.SaveAssetIfDirty(created);
            return created;
        }

        private void DrawDefinition()
        {
            EditorGUILayout.LabelField("技能资产", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedSkill.FindProperty(nameof(SkillDefinition.DisplayName)), new GUIContent("名称"));
            EditorGUILayout.PropertyField(serializedSkill.FindProperty(nameof(SkillDefinition.Animation)), new GUIContent("动画片段"));
            SerializedProperty rate = serializedSkill.FindProperty(nameof(SkillDefinition.FramesPerSecond));
            EditorGUI.BeginChangeCheck();
            int editedRate = EditorGUILayout.DelayedIntField("每秒帧数", rate.intValue);
            if (EditorGUI.EndChangeCheck())
            {
                rate.intValue = Mathf.Max(1, editedRate);
            }
            SerializedProperty duration = serializedSkill.FindProperty(nameof(SkillDefinition.TotalFrames));
            int minimumFrames = 1;
            for (int i = 0; i < hits.arraySize; i++)
            {
                int hit = hits.GetArrayElementAtIndex(i).FindPropertyRelative(nameof(SkillHitFrame.Frame)).intValue;
                minimumFrames = Mathf.Max(minimumFrames, Mathf.Min(hit, int.MaxValue - 1) + 1);
            }
            EditorGUI.BeginChangeCheck();
            int editedDuration = EditorGUILayout.DelayedIntField(
                new GUIContent("总帧数", "若要缩短到最后一次命中之前，请先移动或删除该命中帧。"), duration.intValue);
            if (EditorGUI.EndChangeCheck())
            {
                duration.intValue = Mathf.Max(minimumFrames, editedDuration);
            }
        }

        private void DrawRuler(int count)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("攻击时间轴", EditorStyles.boldLabel);
            Rect rail = GUILayoutUtility.GetRect(100f, 40f, GUILayout.ExpandWidth(true));
            Rect track = new Rect(rail.x + 12f, rail.y, Mathf.Max(1f, rail.width - 24f), rail.height);
            int last = count - 1;
            int control = GUIUtility.GetControlID(FocusType.Passive, rail);
            Event input = Event.current;
            EventType kind = input.GetTypeForControl(control);
            if (kind == EventType.MouseDown && input.button == 0 && rail.Contains(input.mousePosition))
            {
                GUIUtility.hotControl = control;
                playing = false;
            }
            if (GUIUtility.hotControl == control)
            {
                if (kind == EventType.MouseDown || kind == EventType.MouseDrag || kind == EventType.MouseUp)
                {
                    float positionOnRail = Mathf.InverseLerp(track.xMin, track.xMax, input.mousePosition.x);
                    frame = (int)global::System.Math.Round((double)positionOnRail * last);
                    if (kind == EventType.MouseUp)
                    {
                        GUIUtility.hotControl = 0;
                    }
                    input.Use();
                    Repaint();
                }
            }
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }
            EditorGUI.DrawRect(rail, new Color(0.12f, 0.14f, 0.17f));
            int marks = Mathf.Clamp(Mathf.FloorToInt(track.width / 54f), 1, Mathf.Max(1, last));
            for (int i = 0; i <= marks; i++)
            {
                int tick = (int)global::System.Math.Round((double)last * i / marks);
                float x = FrameX(track, tick, last);
                EditorGUI.DrawRect(new Rect(x, track.yMax - 9f, 1f, 6f), Color.gray);
                GUI.Label(new Rect(Mathf.Min(x, rail.xMax - 30f), track.y + 1f, 42f, 18f), tick.ToString(), EditorStyles.miniLabel);
                if (last == 0)
                {
                    break;
                }
            }
            for (int i = 0; i < hits.arraySize; i++)
            {
                int n = hits.GetArrayElementAtIndex(i).FindPropertyRelative(nameof(SkillHitFrame.Frame)).intValue;
                EditorGUI.DrawRect(new Rect(FrameX(track, n, last) - 3f, track.yMax - 20f, 6f, 13f), new Color(1f, 0.58f, 0.22f));
            }
            EditorGUI.DrawRect(new Rect(FrameX(track, frame, last) - 1f, track.y, 2f, track.height), Color.cyan);
        }

        private static float FrameX(Rect track, int index, int last)
        {
            return Mathf.Lerp(track.xMin, track.xMax, index / (float)Mathf.Max(1, last));
        }

        private void DrawTransport(int count)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(playing ? "暂停" : "播放", GUILayout.Width(52f)))
                {
                    playing = !playing;
                    if (playing)
                    {
                        frame = frame == count - 1 ? 0 : frame;
                        playbackStart = EditorApplication.timeSinceStartup - frame / (double)Mathf.Max(1, skill.FramesPerSecond);
                    }
                }
                if (GUILayout.Button("上一帧", GUILayout.Width(56f)))
                {
                    playing = false;
                    frame = Mathf.Max(0, frame - 1);
                }
                if (GUILayout.Button("下一帧", GUILayout.Width(56f)))
                {
                    playing = false;
                    frame = Mathf.Min(count - 1, frame + 1);
                }
                GUILayout.Label("当前帧", GUILayout.Width(46f));
                EditorGUI.BeginChangeCheck();
                int value = EditorGUILayout.DelayedIntField(frame, GUILayout.MinWidth(40f));
                if (EditorGUI.EndChangeCheck())
                {
                    playing = false;
                    frame = Mathf.Clamp(value, 0, count - 1);
                }
                GUILayout.Label($"{frame / (float)Mathf.Max(1, skill.FramesPerSecond):0.000} 秒", GUILayout.Width(72f));
            }
        }

        private void TickPreview()
        {
            if (!playing || skill == null)
            {
                return;
            }
            double elapsedFrames = (EditorApplication.timeSinceStartup - playbackStart) * Mathf.Max(1, skill.FramesPerSecond);
            int last = Mathf.Max(0, skill.TotalFrames - 1);
            frame = (int)global::System.Math.Min(last, elapsedFrames);
            if (elapsedFrames >= last)
            {
                playing = false;
            }
            Repaint();
        }

        private void DrawHits(int count)
        {
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("命中帧", EditorStyles.boldLabel);
                if (GUILayout.Button("在当前帧添加命中", GUILayout.Width(145f)))
                {
                    playing = false;
                    AddHitAtFrame(hits, frame);
                }
            }
            for (int i = 0; i < hits.arraySize; i++)
            {
                SerializedProperty hit = hits.GetArrayElementAtIndex(i);
                SerializedProperty number = hit.FindPropertyRelative(nameof(SkillHitFrame.Frame));
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label("帧号", GUILayout.Width(38f));
                        EditorGUI.BeginChangeCheck();
                        int editedFrame = EditorGUILayout.DelayedIntField(number.intValue, GUILayout.Width(60f));
                        if (EditorGUI.EndChangeCheck())
                        {
                            number.intValue = Mathf.Clamp(editedFrame, 0, count - 1);
                        }
                        if (GUILayout.Button("定位", GUILayout.Width(48f)))
                        {
                            playing = false;
                            frame = number.intValue;
                        }
                        GUILayout.FlexibleSpace();
                        if (GUILayout.Button("删除", GUILayout.Width(48f)))
                        {
                            hits.DeleteArrayElementAtIndex(i);
                            break;
                        }
                    }
                    SerializedProperty damage = hit.FindPropertyRelative(nameof(SkillHitFrame.Damage));
                    EditorGUI.BeginChangeCheck();
                    float editedDamage = EditorGUILayout.FloatField("伤害", damage.floatValue);
                    if (EditorGUI.EndChangeCheck())
                    {
                        damage.floatValue = Mathf.Max(0f, editedDamage);
                    }
                    SerializedProperty radius = hit.FindPropertyRelative(nameof(SkillHitFrame.Radius));
                    EditorGUI.BeginChangeCheck();
                    float editedRadius = EditorGUILayout.FloatField("命中半径", radius.floatValue);
                    if (EditorGUI.EndChangeCheck())
                    {
                        radius.floatValue = Mathf.Max(0.001f, editedRadius);
                    }
                    EditorGUILayout.PropertyField(hit.FindPropertyRelative(nameof(SkillHitFrame.Offset)), new GUIContent("局部偏移"));
                }
            }
        }

        internal static SerializedProperty AddHitAtFrame(SerializedProperty entries, int atFrame)
        {
            int index = entries.arraySize;
            entries.InsertArrayElementAtIndex(index);
            SerializedProperty hit = entries.GetArrayElementAtIndex(index);
            hit.FindPropertyRelative(nameof(SkillHitFrame.Frame)).intValue = atFrame;
            hit.FindPropertyRelative(nameof(SkillHitFrame.Damage)).floatValue = 10f;
            hit.FindPropertyRelative(nameof(SkillHitFrame.Radius)).floatValue = 1f;
            hit.FindPropertyRelative(nameof(SkillHitFrame.Offset)).vector3Value = Vector3.zero;
            return hit;
        }

        private void DrawPreview()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("画面与命中范围预览", EditorStyles.boldLabel);
            previewPrefab = (GameObject)EditorGUILayout.ObjectField("预览模型 / 精灵 Prefab", previewPrefab, typeof(GameObject), false);
            flat = GUILayout.Toolbar(flat ? 0 : 1, new[] { "2D · XY 平面", "3D · 空间" }) == 0;
            Rect rect = GUILayoutUtility.GetRect(100f, 205f, GUILayout.ExpandWidth(true));
            if (preview == null)
            {
                preview = new SkillModelPreview();
            }
            preview.Draw(rect, skill, previewPrefab, frame, flat);
        }
    }
}
