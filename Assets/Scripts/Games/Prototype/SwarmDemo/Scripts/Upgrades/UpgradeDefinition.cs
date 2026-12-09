using System.Globalization;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    [CreateAssetMenu(menuName = "Swarm Demo/Upgrade")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        public UpgradeKind kind;
        public string displayName;
        [TextArea(3, 6)] public string description;
        public Sprite icon;
        public Color accent = new Color(.25f, .95f, .86f);
        [Min(1)] public int maxRank = 3;
        public bool repeatable;
        public UpgradeDefinition prerequisite;
        [Tooltip("每级增加的数值。伤害和射速使用小数比例，其他使用绝对值。")]
        public float valuePerRank = 1;
        [Tooltip("首次生效前的基础值，例如分裂数量偏移、追击基础伤害。")]
        public float baseValue;
        [Tooltip("每级增加的扇形角度，仅扇形弹幕使用。")]
        public float spreadPerRank;
        [Header("次级子弹表现与分裂参数")]
        public Color projectileTint = new Color(.55f, .7f, 1);
        [Min(0)] public float splitDamageMultiplier = .5f;
        [Min(0)] public float splitSpread = 50;
        [Header("城防支援")]
        public SupportBuilding supportPrefab;
        public SupportAttackMode attackMode;
        [Min(0)] public float supportDamage = 5;
        [Min(.05f)] public float attackInterval = 1;
        [Min(.1f)] public float supportRange = 24;
        [Min(.1f)] public float projectileSpeed = 24;
        public Sprite supportProjectileSprite;
        public Vector2 projectileSize = new Vector2(.38f, .1f);
        [Min(0)] public float areaRadius = 2.3f;
        [Min(1)] public int chainTargets = 4;
        [Min(.1f)] public float chainRange = 4;
        [Range(0, 1)] public float chainDamageMultiplier = .8f;
        [Header("营地出兵")]
        public AllyAgent unitPrefab;
        [Min(1)] public int unitsPerWave = 3;
        [Min(1)] public int maxUnits = 6;
        [Min(.1f)] public float spawnInterval = 8;
        [Min(1)] public float unitHealth = 45;
        [Min(.1f)] public float unitSpeed = 3;

        public string GetDescription()
        {
            float damage = supportDamage;
            if (unitPrefab != null && unitPrefab.MeleeSkill != null)
            {
                damage = 0f;
                foreach (var hit in unitPrefab.MeleeSkill.Hits)
                {
                    if (hit != null)
                    {
                        damage += hit.Damage;
                    }
                }
            }
            return description.Replace("{value}", valuePerRank.ToString("0.##", CultureInfo.InvariantCulture))
                .Replace("{percent}", (valuePerRank * 100).ToString("0.##", CultureInfo.InvariantCulture))
                .Replace("{base}", baseValue.ToString("0.##", CultureInfo.InvariantCulture))
                .Replace("{angle}", spreadPerRank.ToString("0.##", CultureInfo.InvariantCulture))
                .Replace("{firstCount}", (baseValue + valuePerRank).ToString("0.##", CultureInfo.InvariantCulture))
                .Replace("{splitPercent}", (splitDamageMultiplier * 100).ToString("0.##", CultureInfo.InvariantCulture))
                .Replace("{damage}", damage.ToString("0.##", CultureInfo.InvariantCulture))
                .Replace("{interval}", attackInterval.ToString("0.##", CultureInfo.InvariantCulture))
                .Replace("{radius}", areaRadius.ToString("0.##", CultureInfo.InvariantCulture))
                .Replace("{chains}", chainTargets.ToString(CultureInfo.InvariantCulture))
                .Replace("{wave}", unitsPerWave.ToString(CultureInfo.InvariantCulture))
                .Replace("{cap}", maxUnits.ToString(CultureInfo.InvariantCulture))
                .Replace("{spawn}", spawnInterval.ToString("0.##", CultureInfo.InvariantCulture));
        }
    }
}
