using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.SkillSystem
{
    [DisallowMultipleComponent]
    public sealed class SkillCaster : MonoBehaviour
    {
        public SkillDefinition Skill;
        public SkillSpace Space = SkillSpace.ThreeD;
        public Transform Origin;
        public Animator AnimationTarget;
        public LayerMask TargetLayers = ~0;
        public bool IncludeTriggers = true;
        public bool ManualTick;

        private readonly SkillPlayback playback = new SkillPlayback();
        private readonly SkillAnimationPlayer animationPlayer = new SkillAnimationPlayer();
        private readonly List<Collider2D> contacts2D = new List<Collider2D>();
        private readonly HashSet<MonoBehaviour> struck = new HashSet<MonoBehaviour>();
        private Collider[] contacts3D = new Collider[16];
        private int castVersion;
        private float bonusDamage;
        private float damageMultiplier;

        public event Action<SkillHitFrame, Vector3> HitFrameReached;
        public Quaternion CastRotation { get; private set; } = Quaternion.identity;

        public bool IsPlaying
        {
            get
            {
                return playback.IsPlaying;
            }
        }

        public void Cast()
        {
            Transform origin = Origin != null ? Origin : transform;
            Cast(Skill, origin.rotation);
        }

        public bool Cast(SkillDefinition skill, Quaternion worldRotation, float bonusDamage = 0f, float damageMultiplier = 1f)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || skill == null || !float.IsFinite(bonusDamage) || !float.IsFinite(damageMultiplier))
            {
                return false;
            }
            Cancel();
            this.bonusDamage = bonusDamage;
            this.damageMultiplier = Mathf.Max(0f, damageMultiplier);
            CastRotation = worldRotation;
            int version = castVersion;
            Animator animator = AnimationTarget;
            if (animator == null && skill.Animation != null)
            {
                animator = GetComponent<Animator>();
            }
            animationPlayer.Play(animator, skill.Animation);
            if (version == castVersion)
            {
                playback.Start(skill, ResolveHit);
            }
            return true;
        }

        private void Update()
        {
            if (!ManualTick)
            {
                Tick(Time.deltaTime);
            }
        }

        public void Tick(float deltaSeconds)
        {
            if (!IsPlaying || !float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
            {
                return;
            }
            int version = castVersion;
            animationPlayer.Tick(deltaSeconds);
            if (version != castVersion)
            {
                return;
            }
            playback.Tick(deltaSeconds);
            if (version == castVersion && !IsPlaying)
            {
                animationPlayer.Stop();
            }
        }

        public void Cancel()
        {
            castVersion++;
            playback.Cancel();
            animationPlayer.Stop();
        }

        private void OnDisable()
        {
            Cancel();
        }

        private Vector3 WorldCenter(SkillHitFrame hit, Quaternion rotation)
        {
            Transform origin = Origin != null ? Origin : transform;
            Vector3 offset = hit.Offset;
            if (Space == SkillSpace.TwoD)
            {
                offset.z = 0f;
            }
            Vector3 center = origin.position + rotation * offset;
            if (Space == SkillSpace.TwoD)
            {
                center.z = origin.position.z;
            }
            return center;
        }

        private void ResolveHit(SkillHitFrame hit)
        {
            int version = castVersion;
            Vector3 center = WorldCenter(hit, CastRotation);
            HitFrameReached?.Invoke(hit, center);
            if (version != castVersion || hit.Radius <= 0f || !float.IsFinite(hit.Radius))
            {
                return;
            }
            struck.Clear();
            float damage = Mathf.Max(0f, (hit.Damage + bonusDamage) * damageMultiplier);
            if (Space == SkillSpace.TwoD)
            {
                Physics2D.SyncTransforms();
                var filter = new ContactFilter2D();
                filter.SetLayerMask(TargetLayers);
                filter.useTriggers = IncludeTriggers;
                gameObject.scene.GetPhysicsScene2D().OverlapCircle(center, hit.Radius, filter, contacts2D);
                for (int i = 0; version == castVersion && i < contacts2D.Count; i++)
                {
                    Deliver(contacts2D[i], hit, damage);
                }
                contacts2D.Clear();
            }
            else
            {
                Physics.SyncTransforms();
                PhysicsScene scene = gameObject.scene.GetPhysicsScene();
                QueryTriggerInteraction triggers = IncludeTriggers ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore;
                int count = scene.OverlapSphere(center, hit.Radius, contacts3D, TargetLayers, triggers);
                while (count == contacts3D.Length)
                {
                    Array.Resize(ref contacts3D, contacts3D.Length * 2);
                    count = scene.OverlapSphere(center, hit.Radius, contacts3D, TargetLayers, triggers);
                }
                for (int i = 0; version == castVersion && i < count; i++)
                {
                    Deliver(contacts3D[i], hit, damage);
                }
                Array.Clear(contacts3D, 0, count);
            }
            struck.Clear();
        }

        private void Deliver(Component collider, SkillHitFrame hit, float damage)
        {
            if (collider == null || collider.transform.IsChildOf(transform))
            {
                return;
            }
            ISkillHitReceiver receiver = collider.GetComponentInParent<ISkillHitReceiver>();
            if (receiver is MonoBehaviour target && target.isActiveAndEnabled && !transform.IsChildOf(target.transform) && struck.Add(target))
            {
                receiver.ReceiveSkillHit(this, hit, damage);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (Skill == null || Skill.Hits == null)
            {
                return;
            }
            Transform origin = Origin != null ? Origin : transform;
            Quaternion rotation = IsPlaying ? CastRotation : origin.rotation;
            Gizmos.color = new Color(1f, 0.64f, 0.18f, 0.8f);
            foreach (SkillHitFrame hit in Skill.Hits)
            {
                if (hit == null || hit.Radius <= 0f)
                {
                    continue;
                }
                Vector3 center = WorldCenter(hit, rotation);
                if (Space == SkillSpace.ThreeD)
                {
                    Gizmos.DrawWireSphere(center, hit.Radius);
                    continue;
                }
                Vector3 last = center + Vector3.right * hit.Radius;
                for (int i = 1; i <= 40; i++)
                {
                    float radians = i * Mathf.PI * 2f / 40f;
                    Vector3 next = center + new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f) * hit.Radius;
                    Gizmos.DrawLine(last, next);
                    last = next;
                }
            }
        }
    }
}
