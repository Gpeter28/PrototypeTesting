using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class DemoUpgradeAssets
    {
        public static UpgradeDefinition[] Ensure()
        {
            var values = new UpgradeDefinition[]
            {
                Create(UpgradeKind.Multishot, "扇形弹幕", "每次射击增加 {value} 发子弹，扇形角度增加 {angle} 度。", 3, 2, 0, 18),
                Create(UpgradeKind.Pierce, "贯穿弹头", "原始子弹额外穿透 {value} 个敌人，攻击更深处的目标。", 3, 1),
                Create(UpgradeKind.Split, "裂变弹头", "首次命中产生分裂弹，首次 {firstCount} 发，之后每级 +{value} 发。分裂弹造成 {splitPercent}% 伤害。", 3, 1, 1),
                Create(UpgradeKind.Power, "高能弹药", "增加 {percent}% 基础伤害，也会增强分裂弹。", 8, .25f),
                Create(UpgradeKind.Haste, "快速装填", "增加 {percent}% 基础射击频率，更快形成火力覆盖。", 3, .2f),
                Create(UpgradeKind.Mobility, "轻量驱动", "移动速度 +{value}，更灵活地穿行于敌群之间。", 3, .8f),
                Create(UpgradeKind.Repair, "应急修复", "立即恢复 {value} 点生命。生命值上限为 100。", 1, 30),
                Create(UpgradeKind.FollowUpCount, "命中追击", "原始子弹命中后，向最近的其他敌人射出追击弹。每级 +{value} 发。", 5, 1),
                Create(UpgradeKind.FollowUpPower, "追击增伤", "每颗追击弹伤害 +{value}，基础伤害 {base}。数量和主弹伤害不变。", 8, 3.5f, 7)
            };
            var followUp = values[8];
            if (!followUp.prerequisite)
            {
                followUp.prerequisite = values[7];
                EditorUtility.SetDirty(followUp);
            }
            AssetDatabase.SaveAssets();
            return values;
        }

        private static UpgradeDefinition Create(UpgradeKind kind, string title, string description,
            int maxRank, float value, float baseValue = 0, float angle = 0)
        {
            string path = "Assets/SwarmDemo/Data/Upgrades/" + kind + ".asset";
            var definition = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
            if (definition)
            {
                return definition;
            }
            definition = ScriptableObject.CreateInstance<UpgradeDefinition>();
            definition.kind = kind;
            definition.displayName = title;
            definition.description = description;
            definition.maxRank = maxRank;
            definition.valuePerRank = value;
            definition.baseValue = baseValue;
            definition.spreadPerRank = angle;
            definition.repeatable = kind == UpgradeKind.Repair;
            definition.projectileTint = kind == UpgradeKind.Split ? new Color(1, .83f, .38f) : new Color(.55f, .7f, 1);
            definition.icon = PrefabAuthoring.Sprite(kind == UpgradeKind.Split || kind == UpgradeKind.FollowUpCount ? "Diamond" : "Ring");
            AssetDatabase.CreateAsset(definition, path);
            return definition;
        }
    }
}
