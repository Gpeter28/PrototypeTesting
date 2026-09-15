using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    [DisallowMultipleComponent]
    public sealed class BuffDemoActor : MonoBehaviour, IDamageReceiver, IAttributeModifierReceiver, IAreaDamageQuery
    {
        [SerializeField] private BuffDemoSettings settings;
        [SerializeField] private int team;
        private readonly Dictionary<long, (string attribute, float flat, float percent)> modifiers =
            new Dictionary<long, (string attribute, float flat, float percent)>();
        private long nextHandle;
        private BuffComponent buffs;

        public float Health { get; private set; }
        public int Hits { get; private set; }
        public long LastSourceId { get; private set; }
        public Action<DamageRequest> DamageObserved { get; set; }

        public bool IsAlive
        {
            get
            {
                return this != null && isActiveAndEnabled && Health > 0f;
            }
        }

        public float Attack
        {
            get
            {
                float flat = 0f;
                float percent = 0f;
                foreach (var modifier in modifiers.Values)
                {
                    if (modifier.attribute == "Attack")
                    {
                        flat += modifier.flat;
                        percent += modifier.percent;
                    }
                }

                return (settings.BaseAttack + flat) * (1f + percent);
            }
        }

        private void Awake()
        {
            if (settings != null)
            {
                Initialize(settings, team);
            }
        }

        public void Initialize(BuffDemoSettings configuration, int actorTeam)
        {
            settings = configuration;
            team = actorTeam;
            buffs = GetComponent<BuffComponent>();
            ResetActor();
        }

        public void ResetActor()
        {
            if (buffs != null)
            {
                buffs.Clear();
            }

            modifiers.Clear();
            Health = settings.MaximumHealth;
            Hits = 0;
            LastSourceId = 0;
        }

        public void ReceiveDamage(DamageRequest request)
        {
            if (!IsAlive || request.Amount <= 0f)
            {
                return;
            }

            Health = Mathf.Max(0f, Health - request.Amount);
            Hits++;
            LastSourceId = request.Source.Id;
            if (Health <= 0f && buffs != null)
            {
                buffs.Clear();
            }

            DamageObserved?.Invoke(request);
        }

        public long AddModifier(string attribute, float flat, float percent)
        {
            long handle = ++nextHandle;
            modifiers.Add(handle, (attribute, flat, percent));
            return handle;
        }

        public void UpdateModifier(long handle, float flat, float percent)
        {
            var previous = modifiers[handle];
            modifiers[handle] = (previous.attribute, flat, percent);
        }

        public void RemoveModifier(long handle)
        {
            modifiers.Remove(handle);
        }

        public void FindTargets(Vector3 center, float radius, LayerMask layers, BuffInstance buff, List<IDamageReceiver> results)
        {
            Collider[] colliders = Physics.OverlapSphere(center, radius, layers, QueryTriggerInteraction.Collide);
            foreach (Collider collider in colliders)
            {
                BuffDemoActor actor = collider.GetComponentInParent<BuffDemoActor>();
                if (actor != null && actor != this && actor.team != team && actor.IsAlive)
                {
                    results.Add(actor);
                }
            }
        }
    }
}

