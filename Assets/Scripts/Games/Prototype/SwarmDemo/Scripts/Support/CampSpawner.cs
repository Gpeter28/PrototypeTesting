using System.Collections.Generic;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class CampSpawner : MonoBehaviour
    {
        [SerializeField] private Transform spawnPoint;
        private readonly List<AllyAgent> units = new List<AllyAgent>();
        private DemoGame game;
        private UpgradeDefinition definition;
        private float cooldown;
        public int LivingCount
        {
            get
            {
                return units.Count;
            }
        }

        public void Initialize(DemoGame owner, UpgradeDefinition data)
        {
            game = owner;
            definition = data;
        }

        private void Update()
        {
            if (!game || !game.Running)
            {
                return;
            }
            units.RemoveAll(unit => !unit || !unit.Alive);
            cooldown -= Time.deltaTime;
            if (cooldown > 0)
            {
                return;
            }
            cooldown = Mathf.Max(.1f, definition.spawnInterval);
            int count = Mathf.Min(definition.unitsPerWave, definition.maxUnits - units.Count);
            for (int i = 0; i < count; i++)
            {
                var position = (Vector2)spawnPoint.position + new Vector2(.2f * i, (i - (count - 1) * .5f) * .6f);
                var unit = Instantiate(definition.unitPrefab, position, Quaternion.identity, game.actorRoot);
                unit.Initialize(game, definition, position);
                units.Add(unit);
                game.supportDirector.Allies.Add(unit);
            }
        }
    }
}
