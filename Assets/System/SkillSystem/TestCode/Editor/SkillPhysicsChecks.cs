using global::System;
using global::System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Peter28.System.SkillSystem
{
    public static class SkillPhysicsChecks
    {
        [MenuItem("Tools/Peter28/Skills/Verify Physics Hits (Play)")]
        private static void RunFromMenu()
        {
            Debug.Log(Run());
        }

        [MenuItem("Tools/Peter28/Skills/Verify Physics Hits (Play)", true)]
        private static bool CanRun()
        {
            return EditorApplication.isPlaying;
        }

        public static string Run()
        {
            if (!EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("Enter Play Mode before running the physics check.");
            }
            var parameters = new CreateSceneParameters(LocalPhysicsMode.Physics2D | LocalPhysicsMode.Physics3D);
            Scene scene = SceneManager.CreateScene("Skill Physics " + Guid.NewGuid().ToString("N"), parameters);
            GameObject root = new GameObject("Transient skill checks");
            SceneManager.MoveGameObjectToScene(root, scene);
            SkillDefinition skill = ScriptableObject.CreateInstance<SkillDefinition>();
            try
            {
                skill.FramesPerSecond = 10;
                skill.TotalFrames = 8;
                skill.Hits = new List<SkillHitFrame>
                {
                    new SkillHitFrame
                    {
                        Frame = 2,
                        Radius = 0.6f,
                        Damage = 10f
                    },
                    new SkillHitFrame
                    {
                        Frame = 5,
                        Radius = 0.6f,
                        Damage = 20f
                    }
                };
                CheckSpace(root.transform, skill, SkillSpace.TwoD, new Vector3(12f, 4f, 0f));
                CheckSpace(root.transform, skill, SkillSpace.ThreeD, new Vector3(-13f, 1f, 4f));
                return "PASS: 2D/3D hit timing, transformed offset, moving origins, layers, trigger selection, compound colliders, dense targets, pause, cancellation and disable.";
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(skill);
                SceneManager.UnloadSceneAsync(scene);
            }
        }

        private static void CheckSpace(Transform parent, SkillDefinition skill, SkillSpace space, Vector3 start)
        {
            bool planar = space == SkillSpace.TwoD;
            GameObject attacker = Child(parent, "Attacker", start);
            SkillCaster caster = attacker.AddComponent<SkillCaster>();
            caster.Space = space;
            caster.Skill = skill;
            caster.ManualTick = true;
            caster.TargetLayers = 1 << 8;
            caster.Origin = Child(attacker.transform, "Weapon origin", start).transform;
            SkillHitProbe self = attacker.AddComponent<SkillHitProbe>();
            Quaternion orientation = planar ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.Euler(0f, 90f, 0f);
            Vector3 offset = planar ? Vector3.right * 2f : Vector3.forward * 2f;
            foreach (SkillHitFrame hit in skill.Hits)
            {
                hit.Offset = offset;
            }
            Vector3 destination = start + Vector3.right * 5f;
            Vector3 expectedCenter = destination + orientation * offset;
            ColliderAt(attacker.transform, space, expectedCenter, false, 8);

            GameObject target = Child(parent, "Compound target", expectedCenter);
            SkillHitProbe compound = target.AddComponent<SkillHitProbe>();
            ColliderAt(target.transform, space, expectedCenter, false, 8);
            ColliderAt(target.transform, space, expectedCenter, true, 8);
            SkillHitProbe trigger = Receiver(parent, space, expectedCenter, true, 8);
            SkillHitProbe excluded = Receiver(parent, space, expectedCenter, false, 9);
            SkillHitProbe otherDimension = Receiver(parent, planar ? SkillSpace.ThreeD : SkillSpace.TwoD, expectedCenter, false, 8);
            SkillHitProbe outside = Receiver(parent, space, expectedCenter + Vector3.up * 2f, false, 8);
            var crowd = new List<SkillHitProbe>();
            for (int i = 0; i < 20; i++)
            {
                crowd.Add(Receiver(parent, space, expectedCenter, false, 8));
            }

            Vector3 impact = Vector3.zero;
            caster.HitFrameReached += (hit, center) =>
            {
                impact = center;
            };
            Require(caster.Cast(skill, orientation, 2f, 1.5f), "active caster accepted skill");
            caster.Tick(0.10f);
            caster.Tick(0f);
            Require(compound.HitCount == 0, "windup and paused clock do not hit");
            caster.Origin.position = destination;
            caster.Tick(0.11f);
            Require((impact - expectedCenter).sqrMagnitude < 0.0001f, "rotated offset follows moved origin");
            Require(compound.HitCount == 1 && Mathf.Approximately(compound.DamageTaken, 18f), "compound target gets exactly one upgraded hit");
            caster.Tick(0.8f);
            Require(!caster.IsPlaying && compound.HitCount == 2 && Mathf.Approximately(compound.DamageTaken, 51f), "long step resolves the second hit");
            Require(self.HitCount == 0 && excluded.HitCount == 0 && outside.HitCount == 0 && otherDimension.HitCount == 0, "space, range, layer and owner filters");
            foreach (SkillHitProbe member in crowd)
            {
                Require(member.HitCount == 2, "query returns every target in a dense group");
            }
            Require(trigger.HitCount == 2, "trigger targets included when enabled");
            caster.IncludeTriggers = false;
            caster.Cast(skill, orientation);
            caster.Tick(0.21f);
            caster.enabled = false;
            caster.Tick(1f);
            Require(!caster.IsPlaying && compound.HitCount == 3 && trigger.HitCount == 2, "disable cancels remaining hit and trigger mask is honored");
            caster.enabled = true;
            caster.HitFrameReached += (hit, center) =>
            {
                caster.Cancel();
            };
            caster.Cast(skill, orientation);
            caster.Tick(0.9f);
            Require(compound.HitCount == 3 && !caster.IsPlaying, "cancelling from frame event prevents damage");
        }

        private static SkillHitProbe Receiver(Transform parent, SkillSpace space, Vector3 center, bool trigger, int layer)
        {
            GameObject target = Child(parent, "Receiver", center);
            ColliderAt(target.transform, space, center, trigger, layer);
            return target.AddComponent<SkillHitProbe>();
        }

        private static void ColliderAt(Transform parent, SkillSpace space, Vector3 center, bool trigger, int layer)
        {
            GameObject part = Child(parent, "Collider", center);
            part.layer = layer;
            if (space == SkillSpace.TwoD)
            {
                CircleCollider2D circle = part.AddComponent<CircleCollider2D>();
                circle.radius = 0.1f;
                circle.isTrigger = trigger;
            }
            else
            {
                SphereCollider sphere = part.AddComponent<SphereCollider>();
                sphere.radius = 0.1f;
                sphere.isTrigger = trigger;
            }
        }

        private static GameObject Child(Transform parent, string name, Vector3 position)
        {
            GameObject child = new GameObject(name);
            SceneManager.MoveGameObjectToScene(child, parent.gameObject.scene);
            child.transform.SetParent(parent, false);
            child.transform.position = position;
            return child;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("Skill physics check failed: " + message);
            }
        }
    }
}
