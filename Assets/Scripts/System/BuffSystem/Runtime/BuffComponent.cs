using global::System;
using global::System.Collections.Generic;
using UnityEngine;

namespace Peter28.System.BuffSystem
{
    [DisallowMultipleComponent]
    public sealed class BuffComponent : MonoBehaviour
    {
        private const double TimeTolerance = 0.000001d;
        private readonly List<BuffInstance> instances = new List<BuffInstance>();
        private readonly Queue<Action> pending = new Queue<Action>();
        private long nextId;
        private bool busy;
        private bool accepting = true;

        public double LogicTime { get; private set; }
        public bool AutomaticTick { get; set; } = true;
        public IDamageReceiver DamageReceiver { get; private set; }
        public IAttributeModifierReceiver AttributeReceiver { get; private set; }
        public IAreaDamageQuery AreaQuery { get; private set; }

        private void Awake()
        {
            Bind(GetComponent<IDamageReceiver>(), GetComponent<IAttributeModifierReceiver>(), GetComponent<IAreaDamageQuery>());
        }

        public void Bind(IDamageReceiver damage, IAttributeModifierReceiver attributes = null, IAreaDamageQuery area = null)
        {
            if (instances.Count > 0 || busy)
            {
                throw new InvalidOperationException("Bind services before adding Buffs.");
            }

            DamageReceiver = damage;
            AttributeReceiver = attributes;
            AreaQuery = area;
        }

        private void OnEnable()
        {
            accepting = true;
        }

        private void OnDisable()
        {
            accepting = false;
            Clear(BuffRemovalReason.OwnerDisabled);
        }

        private void Update()
        {
            if (AutomaticTick)
            {
                Advance(Time.deltaTime);
            }
        }

        // Callback applications are queued and return null; query after the callback completes.
        public BuffInstance Apply(BuffDefinition definition, BuffSource source)
        {
            if (!accepting || !isActiveAndEnabled || (DamageReceiver != null && !DamageReceiver.IsAlive))
            {
                return null;
            }

            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            definition.Validate();
            BuffInstance result = null;
            Execute(() =>
            {
                if (accepting && isActiveAndEnabled && (DamageReceiver == null || DamageReceiver.IsAlive))
                {
                    result = ApplyNow(definition, source);
                }
            });
            return result;
        }

        private BuffInstance ApplyNow(BuffDefinition definition, BuffSource source)
        {
            List<BuffInstance> group = instances.FindAll(b =>
            {
                return b.IsActive && b.BuffId == definition.BuffId && b.Source.Id == source.Id;
            });
            BuffInstance current = group.Count > 0 ? group[0] : null;
            foreach (BuffInstance instance in instances)
            {
                if (instance.IsActive && instance.BuffId == definition.BuffId && instance.Definition != definition)
                {
                    throw new InvalidOperationException("Different definitions share BuffId: " + definition.BuffId);
                }
            }

            if (current != null)
            {
                bool independent = current.StackMode == BuffStackMode.Independent;
                int count = independent ? group.Count : current.StackCount;
                bool full = count >= current.MaxStacks || current.StackMode == BuffStackMode.RefreshOnly;
                if (independent)
                {
                    current = group[0];
                    foreach (BuffInstance candidate in group)
                    {
                        if (candidate.ExpireTime < current.ExpireTime)
                        {
                            current = candidate;
                        }
                    }
                }

                if (full)
                {
                    if (current.OverflowMode == BuffOverflowMode.Reject && current.StackMode != BuffStackMode.RefreshOnly)
                    {
                        return null;
                    }

                    if (current.OverflowMode == BuffOverflowMode.ReplaceEarliest && current.StackMode != BuffStackMode.RefreshOnly)
                    {
                        current.IsActive = false;
                        current.RemovalReason = BuffRemovalReason.Replaced;
                        FinishRemoval(current, BuffRemovalReason.Replaced);
                    }
                    else
                    {
                        if (current.RefreshDuration)
                        {
                            current.ExpireTime = LogicTime + current.Duration;
                        }

                        return current;
                    }
                }
                else if (!independent)
                {
                    current.StackCount++;
                    if (current.RefreshDuration)
                    {
                        current.ExpireTime = LogicTime + current.Duration;
                    }

                    try
                    {
                        foreach (BuffEffectRuntime effect in current.Effects)
                        {
                            if (!current.IsActive)
                            {
                                break;
                            }

                            effect.OnStackChanged();
                        }
                    }
                    catch
                    {
                        Remove(current, BuffRemovalReason.Failed);
                        throw;
                    }

                    return current;
                }
            }

            BuffInstance added = new BuffInstance(++nextId, definition, this, source);
            instances.Add(added);
            try
            {
                foreach (BuffEffectDefinition effectDefinition in definition.Effects)
                {
                    BuffEffectRuntime effect = effectDefinition.CreateRuntime(added);
                    if (effect == null)
                    {
                        throw new InvalidOperationException("Effect factory returned null.");
                    }

                    added.Effects.Add(effect);
                }

                foreach (BuffEffectRuntime effect in added.Effects)
                {
                    if (!added.IsActive)
                    {
                        break;
                    }

                    effect.OnApply();
                }
            }
            catch
            {
                Remove(added, BuffRemovalReason.Failed);
                throw;
            }

            return added;
        }

        public BuffInstance[] GetInstances()
        {
            return instances.FindAll(b =>
            {
                return b.IsActive;
            }).ToArray();
        }

        public bool Remove(BuffInstance instance, BuffRemovalReason reason = BuffRemovalReason.Dispelled)
        {
            if (instance == null || instance.Owner != this || !instance.IsActive)
            {
                return false;
            }

            instance.IsActive = false;
            instance.RemovalReason = reason;
            Execute(() =>
            {
                FinishRemoval(instance, reason);
            });
            return true;
        }

        private void FinishRemoval(BuffInstance instance, BuffRemovalReason reason)
        {
            instances.Remove(instance);
            for (int index = instance.Effects.Count - 1; index >= 0; index--)
            {
                try
                {
                    instance.Effects[index].OnRemove(reason);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }

        public void RemoveBySource(long sourceId)
        {
            foreach (BuffInstance instance in GetInstances())
            {
                if (instance.Source.Id == sourceId)
                {
                    Remove(instance);
                }
            }
        }

        public void Clear(BuffRemovalReason reason = BuffRemovalReason.Dispelled)
        {
            foreach (BuffInstance instance in GetInstances())
            {
                Remove(instance, reason);
            }
        }

        public void Advance(double deltaTime)
        {
            if (!double.IsFinite(deltaTime) || deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            if (busy)
            {
                throw new InvalidOperationException("Cannot recursively advance Buff time.");
            }

            double end = LogicTime + deltaTime;
            if (!double.IsFinite(end))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            Execute(() =>
            {
                while (true)
                {
                    BuffInstance selected = null;
                    BuffEffectRuntime selectedEffect = null;
                    double next = double.PositiveInfinity;
                    foreach (BuffInstance instance in instances)
                    {
                        if (!instance.IsActive)
                        {
                            continue;
                        }

                        foreach (BuffEffectRuntime effect in instance.Effects)
                        {
                            double tickTime = effect.NextTick;
                            if (Math.Abs(tickTime - instance.ExpireTime) <= TimeTolerance)
                            {
                                tickTime = instance.ExpireTime;
                            }

                            if (tickTime <= instance.ExpireTime && tickTime <= end &&
                                (tickTime < next || (tickTime == next && selectedEffect == null)))
                            {
                                selected = instance;
                                selectedEffect = effect;
                                next = tickTime;
                            }
                        }

                        // Equal-time ticks precede expiration.
                        if (instance.ExpireTime <= end && instance.ExpireTime < next)
                        {
                            selected = instance;
                            selectedEffect = null;
                            next = instance.ExpireTime;
                        }
                    }

                    if (selected == null)
                    {
                        break;
                    }

                    LogicTime = next;
                    if (selectedEffect == null)
                    {
                        Remove(selected, BuffRemovalReason.Expired);
                    }
                    else
                    {
                        try
                        {
                            selectedEffect.Tick();
                            if (selected.IsActive && selectedEffect.NextTick <= next)
                            {
                                throw new InvalidOperationException("Periodic effect must advance NextTick.");
                            }
                        }
                        catch (Exception exception)
                        {
                            Remove(selected, BuffRemovalReason.Failed);
                            Debug.LogException(exception, this);
                        }
                    }

                    Drain();
                }

                LogicTime = end;
            });
        }

        private void Execute(Action action)
        {
            if (busy)
            {
                pending.Enqueue(action);
                return;
            }

            busy = true;
            try
            {
                action();
            }
            finally
            {
                try
                {
                    Drain();
                }
                finally
                {
                    busy = false;
                }
            }
        }

        private void Drain()
        {
            while (pending.Count > 0)
            {
                Action action = pending.Dequeue();
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }
    }
}
