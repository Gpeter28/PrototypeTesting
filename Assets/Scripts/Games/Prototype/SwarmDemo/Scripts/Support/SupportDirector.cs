using System.Collections.Generic;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class SupportDirector : MonoBehaviour
    {
        [SerializeField] private Transform[] towerSlots;
        [SerializeField] private Transform[] campSlots;
        [SerializeField] private UpgradeDefinition[] startingSupport;
        [SerializeField] private LightningArc lightningPrefab;
        private readonly Dictionary<UpgradeKind, int> ranks = new Dictionary<UpgradeKind, int>();
        private readonly List<SupportBuilding> buildings = new List<SupportBuilding>();
        public readonly List<AllyAgent> Allies = new List<AllyAgent>();
        private DemoGame game;
        public int TowerCount { get; private set; }
        public int CampCount { get; private set; }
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
            return definition.supportPrefab && Rank(definition.kind) < definition.maxRank
                && (definition.unitPrefab ? CampCount < campSlots.Length : TowerCount < towerSlots.Length);
        }

        public bool Build(UpgradeDefinition definition)
        {
            if (!CanBuild(definition))
            {
                return false;
            }
            bool camp = definition.unitPrefab;
            var slot = camp ? campSlots[CampCount] : towerSlots[TowerCount];
            var building = Instantiate(definition.supportPrefab, slot.position, Quaternion.identity, transform);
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
