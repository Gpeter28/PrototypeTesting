using global::System;
using Peter28.System.UpgradeTreeSystem;
using UnityEngine;
using GameEventSystem = Peter28.System.EventSystem.EventSystem;

namespace Peter28.System.SpaceIncremental
{
    public sealed class SpaceSession : IDisposable
    {
        private readonly Action<SpaceProgress> persist;
        private bool pendingEmergency;
        private bool disposed;
        private SpaceStatsSnapshot stats;

        public SpaceBalance Balance { get; }
        public UpgradeTreeRules Rules { get; private set; }
        public SpaceProgress Progress { get; private set; }
        public SpacePhase Phase { get; private set; } = SpacePhase.Hangar;
        public float Fuel { get; private set; }
        public float Hull { get; private set; }
        public int Cargo { get; private set; }
        public int CargoValue { get; private set; }
        public int LastPayout { get; private set; }
        public int RunKills { get; private set; }
        public float Elapsed { get; private set; }
        public string Message { get; private set; } = "机库待命：出航、打捞、返航升级。";
        public GameEventSystem Events { get; }

        public float MaxFuel
        {
            get
            {
                return stats.MaxFuel;
            }
        }

        public float MaxHull
        {
            get
            {
                return stats.MaxHull;
            }
        }

        public int CargoCapacity
        {
            get
            {
                return stats.CargoCapacity;
            }
        }

        public float Damage
        {
            get
            {
                return stats.Damage;
            }
        }

        public float FireInterval
        {
            get
            {
                return stats.FireInterval;
            }
        }

        public int DroneCount
        {
            get
            {
                return stats.DroneCount;
            }
        }

        public float SalvageMultiplier
        {
            get
            {
                return stats.SalvageMultiplier;
            }
        }

        public SpaceSession(SpaceBalance balance, UpgradeTreeAsset tree, SpaceProgress progress, Action<SpaceProgress> persist)
        {
            if (balance == null || tree == null || progress == null || persist == null)
            {
                throw new ArgumentNullException("战斗配置、升级树、进度与保存回调均不能为空。");
            }
            balance.Validate();
            progress.Validate();
            Balance = balance;
            Progress = progress.Clone();
            Rules = new UpgradeTreeRules(tree, Progress.TreeState);
            if (Rules.ValidationErrors.Count > 0)
            {
                throw new ArgumentException("升级树配置无效：" + string.Join("；", Rules.ValidationErrors));
            }
            foreach (UpgradeNodeRank rank in Progress.TreeState.Ranks)
            {
                UpgradeNode node = tree.Find(rank.Id);
                if (node == null || rank.Level > node.MaxLevel)
                {
                    throw new ArgumentException("存档含未知或超出等级上限的升级：" + rank.Id);
                }
            }
            this.persist = persist;
            Events = new GameEventSystem();
            stats = new SpaceStatsSnapshot(Balance, Rules);
            Fuel = MaxFuel;
            Hull = MaxHull;
        }

        public bool TryLaunch()
        {
            ThrowIfDisposed();
            if (Phase != SpacePhase.Hangar)
            {
                return false;
            }
            stats = new SpaceStatsSnapshot(Balance, Rules);
            Fuel = MaxFuel;
            Hull = MaxHull;
            Cargo = 0;
            CargoValue = 0;
            RunKills = 0;
            Elapsed = 0f;
            pendingEmergency = false;
            Phase = SpacePhase.Flying;
            Message = "自动武器已启动；货舱满后可继续战斗，返航才会出售。";
            Publish();
            return true;
        }

        public void Tick(float dt)
        {
            ThrowIfDisposed();
            if (Phase != SpacePhase.Flying || !Finite(dt) || dt <= 0f)
            {
                return;
            }
            float seconds = Mathf.Min(dt, Fuel);
            Elapsed = Mathf.Min(86400f, Elapsed + seconds);
            Fuel = Mathf.Max(0f, Fuel - seconds);
            if (Fuel <= 0f)
            {
                TryReturn();
                return;
            }
            Publish();
        }

        public void RecordKill(int baseValue)
        {
            ThrowIfDisposed();
            if (Phase != SpacePhase.Flying || baseValue < 0)
            {
                return;
            }
            try
            {
                int nextKills = checked(RunKills + 1);
                if (Cargo < CargoCapacity)
                {
                    decimal multiplier = (decimal)Math.Round(SalvageMultiplier, 6);
                    int loot = checked((int)decimal.Floor(baseValue * multiplier));
                    int nextValue = checked(CargoValue + loot);
                    int nextCargo = checked(Cargo + 1);
                    CargoValue = nextValue;
                    Cargo = nextCargo;
                }
                RunKills = nextKills;
                if (Cargo >= CargoCapacity)
                {
                    Message = "货舱已满：继续战斗不再增加打捞，按返航出售。";
                }
            }
            catch (OverflowException)
            {
                Message = "本轮打捞计数已达上限，本次战利品未入舱。";
            }
        }

        public void ApplyDamage(float amount)
        {
            ThrowIfDisposed();
            if (Phase != SpacePhase.Flying || !Finite(amount) || amount <= 0f)
            {
                return;
            }
            Hull = Mathf.Max(0f, Hull - amount);
            if (Hull <= 0f)
            {
                TryReturn(true);
            }
        }

        public bool TryReturn(bool emergency = false)
        {
            ThrowIfDisposed();
            if (Phase == SpacePhase.Hangar)
            {
                return false;
            }
            if (Phase == SpacePhase.Flying)
            {
                pendingEmergency = emergency || Hull <= 0f;
                Phase = SpacePhase.SettlementPending;
            }
            try
            {
                SpaceProgress candidate = Progress.Clone();
                int payout = pendingEmergency ? CargoValue / 2 : CargoValue;
                candidate.Bank = checked(candidate.Bank + payout);
                candidate.CompletedRuns = checked(candidate.CompletedRuns + 1);
                candidate.TotalKills = checked(candidate.TotalKills + RunKills);
                candidate.TreeState.SetCounter("completed_runs", candidate.CompletedRuns);
                candidate.TreeState.SetCounter("total_kills", candidate.TotalKills);
                candidate.Validate();
                UpgradeTreeRules candidateRules = new UpgradeTreeRules(Rules.Tree, candidate.TreeState);
                persist(candidate);
                Progress = candidate;
                Rules = candidateRules;
                LastPayout = payout;
                Phase = SpacePhase.Hangar;
                Message = pendingEmergency ? "紧急救援完成，保住一半打捞价值。" : "返航完成：打捞已出售，可以永久升级。";
            }
            catch (Exception exception)
            {
                Message = "结算未保存；本轮保留，请重试返航。" + exception.Message;
                Publish();
                return false;
            }
            Publish();
            return true;
        }

        public bool TryBuy(string id, out string reason)
        {
            ThrowIfDisposed();
            if (Phase != SpacePhase.Hangar)
            {
                reason = "请先完成返航结算。";
                return false;
            }
            try
            {
                SpaceProgress candidate = Progress.Clone();
                UpgradeTreeRules candidateRules = new UpgradeTreeRules(Rules.Tree, candidate.TreeState);
                if (!candidateRules.Buy(id, ref candidate.Bank, out reason))
                {
                    return false;
                }
                candidate.Validate();
                SpaceStatsSnapshot candidateStats = new SpaceStatsSnapshot(Balance, candidateRules);
                persist(candidate);
                Progress = candidate;
                Rules = candidateRules;
                stats = candidateStats;
                Fuel = MaxFuel;
                Hull = MaxHull;
                reason = "永久升级已保存。";
                Message = reason;
            }
            catch (Exception exception)
            {
                reason = "升级未保存，金币与等级保持原样。" + exception.Message;
                Message = reason;
                return false;
            }
            Publish();
            return true;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            Events.Dispose();
            disposed = true;
        }

        private void Publish()
        {
            Events.Publish(new SpaceSessionChangedEvent(this));
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(SpaceSession));
            }
        }

        private static bool Finite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
