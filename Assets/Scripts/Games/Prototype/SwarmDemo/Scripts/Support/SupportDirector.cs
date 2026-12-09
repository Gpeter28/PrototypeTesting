using System.Collections.Generic;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class SupportDirector : MonoBehaviour
    {
        [SerializeField] private Transform[] towerSlots;
        [SerializeField] private Transform[] campSlots;
        [SerializeField] private UpgradeDefinition[] campRoster;
        [SerializeField] private Material reserveCanvas;
        [SerializeField] private UpgradeDefinition[] startingSupport;
        [SerializeField] private LightningArc lightningPrefab;
        private readonly Dictionary<UpgradeKind, int> ranks = new Dictionary<UpgradeKind, int>();
        private readonly List<SupportBuilding> buildings = new List<SupportBuilding>();
        public readonly List<AllyAgent> Allies = new List<AllyAgent>();
        private DemoGame game;
        private SupportBuilding[] reserveCamps;
        public int TowerCount { get; private set; }
        public int CampCount { get; private set; }
        public int CampCapacity
        {
            get
            {
                return campSlots != null ? campSlots.Length : 0;
            }
        }
        public IReadOnlyList<SupportBuilding> Buildings
        {
            get
            {
                return buildings;
            }
        }

        public void Initialize(DemoGame owner)
        {
            game = owner;
            if (campRoster != null && campRoster.Length == CampCapacity)
            {
                reserveCamps = new SupportBuilding[CampCapacity];
                for (int i = 0; i < reserveCamps.Length; i++)
                {
                    var plan = campRoster[i];
                    var quarters = Instantiate(plan.supportPrefab, campSlots[i], false);
                    quarters.PrepareCamp(plan, reserveCanvas);
                    reserveCamps[i] = quarters;
                }
            }
            foreach (var definition in startingSupport)
            {
                Build(definition);
            }
        }

        public int Rank(UpgradeKind kind)
        {
            return ranks.TryGetValue(kind, out int value) ? value : 0;
        }

        public bool CanBuild(UpgradeDefinition definition)
        {
            return AvailableSlot(definition) >= 0;
        }

        private int AvailableSlot(UpgradeDefinition definition)
        {
            if (!definition.supportPrefab || Rank(definition.kind) >= definition.maxRank)
            {
                return -1;
            }
            if (!definition.unitPrefab)
            {
                return TowerCount < towerSlots.Length ? TowerCount : -1;
            }
            if (reserveCamps == null)
            {
                return CampCount < CampCapacity ? CampCount : -1;
            }
            for (int i = 0; i < reserveCamps.Length; i++)
            {
                var quarters = reserveCamps[i];
                if (quarters && quarters.Definition.kind == definition.kind)
                {
                    return i;
                }
            }
            return -1;
        }

        public bool Build(UpgradeDefinition definition)
        {
            int index = AvailableSlot(definition);
            if (index < 0)
            {
                return false;
            }
            bool camp = definition.unitPrefab;
            SupportBuilding building;
            if (camp && reserveCamps != null)
            {
                building = reserveCamps[index];
                reserveCamps[index] = null;
            }
            else
            {
                var slot = camp ? campSlots[index] : towerSlots[index];
                building = Instantiate(definition.supportPrefab, slot, false);
            }
            building.Initialize(game, definition);
            buildings.Add(building);
            ranks[definition.kind] = Rank(definition.kind) + 1;
            if (camp)
            {
                CampCount++;
            }
            else
            {
                TowerCount++;
            }
            return true;
        }

        public AllyAgent FindClosestAlly(Vector2 origin, float maxDistance)
        {
            AllyAgent best = null;
            float squared = maxDistance * maxDistance;
            foreach (var ally in Allies)
            {
                if (!ally || !ally.Alive)
                {
                    continue;
                }
                float distance = (ally.Position - origin).sqrMagnitude;
                if (distance < squared)
                {
                    squared = distance;
                    best = ally;
                }
            }
            return best;
        }

        public void ShowLightning(Vector2 from, Vector2 to)
        {
            var arc = Instantiate(lightningPrefab, transform);
            arc.Initialize(game, from, to);
        }
    }
}
