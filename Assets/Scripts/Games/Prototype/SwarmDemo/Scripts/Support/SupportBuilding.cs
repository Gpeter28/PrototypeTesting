using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class SupportBuilding : MonoBehaviour
    {
        public UpgradeDefinition Definition { get; private set; }

        public void Initialize(DemoGame game, UpgradeDefinition definition)
        {
            Definition = definition;
            name = definition.displayName;
            if (TryGetComponent<TowerWeapon>(out var tower))
            {
                tower.Initialize(game, definition);
            }
            if (TryGetComponent<CampSpawner>(out var camp))
            {
                camp.Initialize(game, definition);
            }
        }
    }
}
