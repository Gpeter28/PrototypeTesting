using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class SupportBuilding : MonoBehaviour
    {
        public UpgradeDefinition Definition { get; private set; }
        private SpriteRenderer tent;
        private Material fieldCanvas;

        public void PrepareCamp(UpgradeDefinition definition, Material reserveCanvas)
        {
            Definition = definition;
            GetComponent<CampSpawner>().enabled = false;
            var cloth = transform.Find("Tent");
            if (reserveCanvas && cloth && cloth.TryGetComponent(out tent))
            {
                fieldCanvas = tent.sharedMaterial;
                tent.sharedMaterial = reserveCanvas;
            }
        }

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
                if (tent)
                {
                    tent.sharedMaterial = fieldCanvas;
                }
                camp.Initialize(game, definition);
                camp.enabled = true;
            }
        }
    }
}
