using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.SkillSystem
{
    internal sealed class SkillModelPreview : IDisposable
    {
        private readonly PreviewRenderUtility utility = new PreviewRenderUtility();
        private readonly Vector3[] circle = new Vector3[65];
        private GameObject source;
        private GameObject model;
        private AnimationClip sampledClip;
        private int sampledFrame = -1;
        private int sampledRate;
        private Bounds restBounds;

        internal SkillModelPreview()
        {
            utility.camera.orthographic = true;
            utility.camera.clearFlags = CameraClearFlags.Color;
            utility.camera.backgroundColor = new Color(0.095f, 0.11f, 0.13f);
            utility.ambientColor = new Color(0.65f, 0.65f, 0.65f);
            utility.lights[0].intensity = 1.2f;
            utility.lights[0].transform.rotation = Quaternion.Euler(35f, 30f, 0f);
            utility.lights[1].intensity = 0.7f;
        }

        internal GameObject SamplePose(SkillDefinition skill, GameObject prefab, int frame)
        {
            if (source != prefab || sampledClip != skill.Animation)
            {
                Rebuild(prefab);
                sampledClip = skill.Animation;
            }
            if (model != null && sampledClip != null && (frame != sampledFrame || sampledRate != skill.FramesPerSecond))
            {
                float time = frame / (float)Mathf.Max(1, skill.FramesPerSecond);
                sampledClip.SampleAnimation(model, Mathf.Min(time, sampledClip.length));
                sampledFrame = frame;
                sampledRate = skill.FramesPerSecond;
            }
            return model;
        }

        internal void Draw(Rect rect, SkillDefinition skill, GameObject prefab, int frame, bool flat)
        {
            if (Event.current.type != EventType.Repaint || rect.width < 2f || rect.height < 2f)
            {
                return;
            }
            SamplePose(skill, prefab, frame);

            Bounds bounds = restBounds;
            bounds.Encapsulate(Vector3.zero);
            foreach (SkillHitFrame hit in skill.Hits)
            {
                if (hit == null)
                {
                    continue;
                }
                Vector3 point = PreviewPoint(hit.Offset, flat);
                bounds.Encapsulate(new Bounds(point, Vector3.one * (2f * hit.Radius)));
            }
            Camera camera = utility.camera;
            Quaternion view = flat ? Quaternion.identity : Quaternion.Euler(21f, -28f, 0f);
            float distance = Mathf.Max(3f, bounds.extents.magnitude * 2f + 1f);
            camera.transform.SetPositionAndRotation(bounds.center - view * Vector3.forward * distance, view);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = distance * 3f;
            camera.orthographicSize = Mathf.Max(0.75f, bounds.extents.magnitude * 1.08f)
                / Mathf.Min(1f, rect.width / rect.height);

            if (model != null)
            {
                utility.BeginPreview(rect, GUIStyle.none);
                utility.Render(true);
                Texture rendered = utility.EndPreview();
                GUI.DrawTexture(rect, rendered, ScaleMode.StretchToFill, false);
            }
            else
            {
                EditorGUI.DrawRect(rect, camera.backgroundColor);
            }
            camera.aspect = rect.width / rect.height;
            Handles.BeginGUI();
            Color previous = Handles.color;
            Vector2 origin = Project(camera, rect, Vector3.zero);
            Handles.color = new Color(0.45f, 0.48f, 0.52f);
            Handles.DrawLine(origin - Vector2.right * 5f, origin + Vector2.right * 5f);
            Handles.DrawLine(origin - Vector2.up * 5f, origin + Vector2.up * 5f);
            Handles.color = new Color(1f, 0.58f, 0.22f);
            foreach (SkillHitFrame hit in skill.Hits)
            {
                if (hit == null || hit.Frame != frame)
                {
                    continue;
                }
                Vector3 center = PreviewPoint(hit.Offset, flat);
                for (int i = 0; i < circle.Length; i++)
                {
                    float angle = 2f * Mathf.PI * i / (circle.Length - 1);
                    Vector3 direction = camera.transform.right * Mathf.Cos(angle) + camera.transform.up * Mathf.Sin(angle);
                    circle[i] = Project(camera, rect, center + direction * hit.Radius);
                }
                Handles.DrawAAPolyLine(2.5f, circle);
            }
            Handles.color = previous;
            Handles.EndGUI();
        }

        private static Vector3 PreviewPoint(Vector3 point, bool flat)
        {
            if (flat)
            {
                point.z = 0f;
            }
            return point;
        }

        private static Vector2 Project(Camera camera, Rect rect, Vector3 world)
        {
            Vector3 point = camera.WorldToViewportPoint(world);
            return new Vector2(rect.x + rect.width * point.x, rect.yMax - rect.height * point.y);
        }

        private void Rebuild(GameObject prefab)
        {
            if (model != null)
            {
                UnityEngine.Object.DestroyImmediate(model);
            }
            source = prefab;
            sampledFrame = -1;
            restBounds = new Bounds(Vector3.zero, Vector3.one * 0.25f);
            if (prefab == null)
            {
                return;
            }

            // Copy visual components only. ExecuteAlways scripts and gameplay callbacks never enter the preview.
            var bones = new Dictionary<Transform, Transform>();
            model = EditorUtility.CreateGameObjectWithHideFlags(prefab.name, HideFlags.HideAndDontSave);
            utility.AddSingleGO(model);
            CopyHierarchy(prefab.transform, model.transform, bones);
            foreach (var pair in bones)
            {
                CopyRenderers(pair.Key.gameObject, pair.Value.gameObject, bones);
            }
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                restBounds.Encapsulate(renderer.bounds);
            }
        }

        private static void CopyHierarchy(Transform original, Transform copy, Dictionary<Transform, Transform> bones)
        {
            bones.Add(original, copy);
            copy.localScale = original.localScale;
            if (copy.parent != null)
            {
                copy.SetLocalPositionAndRotation(original.localPosition, original.localRotation);
                copy.gameObject.SetActive(original.gameObject.activeSelf);
            }
            for (int i = 0; i < original.childCount; i++)
            {
                Transform child = original.GetChild(i);
                GameObject clone = EditorUtility.CreateGameObjectWithHideFlags(child.name, HideFlags.HideAndDontSave);
                clone.transform.SetParent(copy, false);
                CopyHierarchy(child, clone.transform, bones);
            }
        }

        private static void CopyRenderers(GameObject original, GameObject copy, Dictionary<Transform, Transform> bones)
        {
            if (original.TryGetComponent(out SpriteRenderer sprite))
            {
                SpriteRenderer clone = copy.AddComponent<SpriteRenderer>();
                EditorUtility.CopySerialized(sprite, clone);
            }
            if (original.TryGetComponent(out MeshFilter filter) && original.TryGetComponent(out MeshRenderer mesh))
            {
                copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                MeshRenderer clone = copy.AddComponent<MeshRenderer>();
                clone.sharedMaterials = mesh.sharedMaterials;
                clone.enabled = mesh.enabled;
            }
            if (original.TryGetComponent(out SkinnedMeshRenderer skin))
            {
                SkinnedMeshRenderer clone = copy.AddComponent<SkinnedMeshRenderer>();
                clone.sharedMesh = skin.sharedMesh;
                clone.sharedMaterials = skin.sharedMaterials;
                clone.localBounds = skin.localBounds;
                clone.enabled = skin.enabled;
                clone.updateWhenOffscreen = true;
                Transform[] joints = skin.bones;
                for (int i = 0; i < joints.Length; i++)
                {
                    Transform joint = joints[i];
                    joints[i] = joint != null && bones.TryGetValue(joint, out Transform mapped) ? mapped : null;
                }
                clone.bones = joints;
                if (skin.rootBone != null && bones.TryGetValue(skin.rootBone, out Transform root))
                {
                    clone.rootBone = root;
                }
            }
            if (original.TryGetComponent(out Animator animator))
            {
                Animator clone = copy.AddComponent<Animator>();
                clone.fireEvents = false;
                clone.avatar = animator.avatar;
                clone.applyRootMotion = false;
            }
        }

        public void Dispose()
        {
            utility.Cleanup();
        }
    }
}
