using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class SupportUpgradeAssets
    {
        public static UpgradeDefinition[] Ensure()
        {
            return new UpgradeDefinition[]
            {
                Create(UpgradeKind.ArrowTower, "箭塔", SupportAttackMode.Arrow, new Color(.88f, .72f, .35f), 5, .28f, 26),
                Create(UpgradeKind.CannonTower, "炮塔", SupportAttackMode.Explosion, new Color(1, .52f, .25f), 38, 2.8f, 27),
                Create(UpgradeKind.LightningTower, "闪电塔", SupportAttackMode.Lightning, new Color(.54f, .69f, 1), 16, 1.25f, 24),
                Create(UpgradeKind.InfantryCamp, "步兵营地", SupportAttackMode.Melee, new Color(.27f, .61f, .63f), 10, .8f, .85f),
                Create(UpgradeKind.ArcherCamp, "弓兵营地", SupportAttackMode.Arrow, new Color(.45f, .75f, .44f), 7, .9f, 7.5f),
                Create(UpgradeKind.GeneralCamp, "将军营地", SupportAttackMode.Melee, new Color(.94f, .80f, .39f), 30, 1.2f, 1.1f)
            };
        }

        private static UpgradeDefinition Create(UpgradeKind kind, string name, SupportAttackMode mode, Color accent,
            float damage, float interval, float range)
        {
            string path = "Assets/SwarmDemo/Data/Upgrades/" + kind + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
            if (existing)
            {
                return existing;
            }
            bool camp = kind == UpgradeKind.InfantryCamp || kind == UpgradeKind.ArcherCamp || kind == UpgradeKind.GeneralCamp;
            var definition = ScriptableObject.CreateInstance<UpgradeDefinition>();
            definition.kind = kind;
            definition.displayName = (camp ? "启用 · " : "增建 · ") + name;
            definition.maxRank = camp ? SupportSceneBuilder.CampCapacityFor(kind) : 2;
            definition.attackMode = mode;
            definition.accent = accent;
            definition.supportDamage = damage;
            definition.attackInterval = interval;
            definition.supportRange = range;
            definition.icon = PrefabAuthoring.Sprite(mode == SupportAttackMode.Lightning ? "Diamond" : mode == SupportAttackMode.Explosion ? "Disc" : "Ring");
            definition.supportPrefab = camp ? SupportPrefabBuilder.Camp(kind.ToString(), accent, kind == UpgradeKind.InfantryCamp ? "Square" : kind == UpgradeKind.ArcherCamp ? "Ring" : "Diamond")
                : SupportPrefabBuilder.Tower(kind.ToString(), mode, accent);
            definition.projectileSpeed = mode == SupportAttackMode.Explosion ? 13 : 25;
            definition.projectileSize = mode == SupportAttackMode.Explosion ? Vector2.one * .42f : new Vector2(.42f, .085f);
            definition.supportProjectileSprite = PrefabAuthoring.Sprite(mode == SupportAttackMode.Explosion ? "Disc" : "Square");
            if (camp)
            {
                bool general = kind == UpgradeKind.GeneralCamp;
                bool archer = kind == UpgradeKind.ArcherCamp;
                definition.unitPrefab = SupportPrefabBuilder.Unit(general ? "AllyGeneral" : archer ? "AllyArcher" : "AllyInfantry", archer, general);
                definition.unitsPerWave = general ? 1 : archer ? 2 : 3;
                definition.maxUnits = general ? 1 : archer ? 4 : 6;
                definition.spawnInterval = general ? 14 : archer ? 10 : 8;
                definition.unitHealth = general ? 220 : archer ? 28 : 45;
                definition.unitSpeed = general ? 2.7f : archer ? 2.8f : 3.2f;
                definition.areaRadius = general ? 1.6f : 0;
                definition.description = general ? "启用将军营地，派出 1 名重甲将军，近战范围伤害 {damage}。在场上限 {cap}，阵亡后按 {spawn} 秒间隔补充。"
                    : "启用" + name + "，每 {spawn} 秒派出 {wave} 名友军，每营在场上限 {cap}。单次伤害 {damage}，阵亡后补充。";
            }
            else
            {
                definition.description = mode == SupportAttackMode.Arrow ? "城墙上新增 1 座箭塔。每 {interval} 秒射击，伤害 {damage}。高射速，持续压制。"
                    : mode == SupportAttackMode.Explosion ? "城墙上新增 1 座炮塔。每 {interval} 秒发射炮弹，伤害 {damage}，爆炸半径 {radius}。低射速，范围轰击。"
                    : "城墙上新增 1 座闪电塔。每 {interval} 秒攻击，初始伤害 {damage}，最多命中 {chains} 个不同敌人，逐跳衰减。";
            }
            AssetDatabase.CreateAsset(definition, path);
            return definition;
        }
    }
}
