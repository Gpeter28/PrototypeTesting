using global::System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Peter28.System.SkillSystem
{
    public static class SkillAuthoringChecks
    {
        [MenuItem("Tools/Peter28/Skills/Verify Authoring")]
        private static void RunMenu()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("请在编辑模式运行技能创作检查。");
            }
            string folderName = "SkillAuthoringCheck_" + Guid.NewGuid().ToString("N");
            string folder = "Assets/" + folderName;
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets", folderName)))
            {
                throw new InvalidOperationException("无法创建临时技能检查目录。");
            }
            try
            {
                string path = folder + "/TwoHits.asset";
                SkillDefinition skill = SkillEditorWindow.CreateSkillAsset(path);
                var clip = new AnimationClip();
                var position = EditorCurveBinding.FloatCurve("Hand", typeof(Transform), "m_LocalPosition.x");
                AnimationUtility.SetEditorCurve(clip, position, AnimationCurve.Linear(0f, 0f, 1f, 4f));
                AssetDatabase.CreateAsset(clip, folder + "/Swing.anim");
                using (var edit = new SerializedObject(skill))
                {
                    edit.FindProperty(nameof(SkillDefinition.DisplayName)).stringValue = "双段打击";
                    edit.FindProperty(nameof(SkillDefinition.FramesPerSecond)).intValue = 20;
                    edit.FindProperty(nameof(SkillDefinition.TotalFrames)).intValue = 24;
                    edit.FindProperty(nameof(SkillDefinition.Animation)).objectReferenceValue = clip;
                    SerializedProperty hits = edit.FindProperty(nameof(SkillDefinition.Hits));
                    SkillEditorWindow.AddHitAtFrame(hits, 4);
                    SerializedProperty second = SkillEditorWindow.AddHitAtFrame(hits, 12);
                    second.FindPropertyRelative(nameof(SkillHitFrame.Damage)).floatValue = 27f;
                    second.FindPropertyRelative(nameof(SkillHitFrame.Offset)).vector3Value = new Vector3(2f, 0f, 1f);
                    edit.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(skill);
                AssetDatabase.SaveAssetIfDirty(skill);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                SkillDefinition loaded = AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
                Require(loaded != null && loaded.DisplayName == "双段打击" && loaded.Animation == clip
                    && loaded.TotalFrames == 24 && loaded.FramesPerSecond == 20, "技能名称、帧率、时长或动画未正确重载");
                Require(loaded.Hits.Count == 2 && loaded.Hits[0].Frame == 4 && loaded.Hits[1].Frame == 12
                    && loaded.Hits[1].Damage == 27f && loaded.Hits[1].Offset == new Vector3(2f, 0f, 1f)
                    && loaded.Hits[1].Radius == 1f, "命中帧未正确保存");
                CheckUndo(loaded);
                CheckPreview(loaded);
                return "PASS: skill creation, two authored hits, asset reload, Undo, forward/backward preview and source isolation.";
            }
            finally
            {
                AssetDatabase.DeleteAsset(folder);
            }
        }

        private static void CheckUndo(SkillDefinition skill)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                using (var edit = new SerializedObject(skill))
                {
                    SkillEditorWindow.AddHitAtFrame(edit.FindProperty(nameof(SkillDefinition.Hits)), 12);
                    edit.ApplyModifiedProperties();
                }
                Undo.FlushUndoRecordObjects();
                Require(skill.Hits.Count == 3, "未能在相同帧上追加命中");
            }
            finally
            {
                Undo.RevertAllDownToGroup(group);
            }
            Require(skill.Hits.Count == 2 && skill.Hits[1].Damage == 27f, "撤销后没有恢复原命中列表");
        }

        private static void CheckPreview(SkillDefinition skill)
        {
            Scene userScene = SceneManager.GetActiveScene();
            bool dirtyBefore = userScene.isDirty;
            Scene testScene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject rig = EditorUtility.CreateGameObjectWithHideFlags("Rig", HideFlags.HideAndDontSave, typeof(BoxCollider));
                SceneManager.MoveGameObjectToScene(rig, testScene);
                GameObject hand = EditorUtility.CreateGameObjectWithHideFlags("Hand", HideFlags.HideAndDontSave, typeof(SpriteRenderer));
                hand.transform.SetParent(rig.transform, false);
                using (var preview = new SkillModelPreview())
                {
                    GameObject instance = preview.SamplePose(skill, rig, 10);
                    Transform shown = instance.transform.Find("Hand");
                    Require(instance != rig && instance.scene != testScene && shown != null, "预览没有使用独立场景中的模型副本");
                    Require(instance.GetComponent<Collider>() == null && shown.GetComponent<SpriteRenderer>() != null, "预览模型的组件未正确隔离");
                    Require(Mathf.Abs(shown.localPosition.x - 2f) < 0.01f, "第 10 帧的动画采样不正确");
                    preview.SamplePose(skill, rig, 0);
                    Require(Mathf.Abs(shown.localPosition.x) < 0.01f && hand.transform.localPosition == Vector3.zero, "回拖后模型或原物体姿态不正确");
                    Require(preview.SamplePose(skill, null, 4) == null, "纯范围预览仍有模型实例");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(testScene);
            }
            Require(SceneManager.GetActiveScene() == userScene && userScene.isDirty == dirtyBefore, "预览改变了当前场景");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
