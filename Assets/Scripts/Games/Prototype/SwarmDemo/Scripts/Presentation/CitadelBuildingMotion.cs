using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    internal sealed class CitadelBuildingMotion
    {
        private readonly SpriteRenderer surface;
        private readonly Sprite restingSprite;
        private readonly Sprite[] poses;
        private readonly Vector3 restingPosition;
        private readonly Vector3 restingScale;
        private readonly UpgradeKind kind;
        private readonly float duration;
        private float remaining;

        public CitadelBuildingMotion(SpriteRenderer renderer, UpgradeKind buildingKind)
        {
            surface = renderer;
            restingSprite = renderer.sprite;
            restingPosition = renderer.transform.localPosition;
            restingScale = renderer.transform.localScale;
            kind = buildingKind;
            duration = .84f;
            if (kind == UpgradeKind.ArrowTower)
            {
                duration = .24f;
            }
            else if (kind == UpgradeKind.CannonTower || kind == UpgradeKind.LightningTower)
            {
                duration = .38f;
            }

            if (kind != UpgradeKind.CannonTower)
            {
                poses = Resources.LoadAll<Sprite>("CitadelBuildingMotions/" + restingSprite.name);
                global::System.Array.Sort(poses, CompareFrames);
            }
        }

        private static int CompareFrames(Sprite left, Sprite right)
        {
            return string.CompareOrdinal(left.name, right.name);
        }

        public void Trigger()
        {
            remaining = duration;
            Draw(0f);
        }

        public void Advance(float deltaTime)
        {
            if (remaining <= 0f || deltaTime <= 0f)
            {
                return;
            }
            remaining = Mathf.Max(0f, remaining - deltaTime);
            Draw(1f - remaining / duration);
        }

        private void Draw(float progress)
        {
            float strength = (1f - progress) * (1f - progress);
            if (kind == UpgradeKind.CannonTower || kind == UpgradeKind.ArrowTower)
            {
                float kick = kind == UpgradeKind.CannonTower ? .34f : .13f;
                surface.transform.localPosition = restingPosition + Vector3.left * (kick * strength);
            }
            else if (kind == UpgradeKind.LightningTower)
            {
                surface.transform.localScale = restingScale * (1f + .22f * strength);
            }
            else
            {
                float lift = Mathf.Clamp01(.25f + progress / .19f);
                float settle = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.43f, 1f, progress));
                strength = lift * settle;
            }
            if (poses != null && poses.Length == 5)
            {
                int pose = Mathf.RoundToInt(4f * strength);
                surface.sprite = pose == 0 ? restingSprite : poses[pose];
            }
        }
    }
}
