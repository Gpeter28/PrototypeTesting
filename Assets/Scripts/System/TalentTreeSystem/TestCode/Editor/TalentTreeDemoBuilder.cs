using global::System;
using global::System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace Peter28.System.TalentTreeSystem
{
    public static class TalentTreeDemoBuilder
    {
        public const string Root = "Assets/Scripts/System/TalentTreeSystem/TestCode";
        public const string ScenePath = Root + "/TalentTreeSystem.unity";
        public const string AssetPath = Root + "/Data/TalentTree.asset";
        public const string JsonPath = Root + "/Data/TalentTree.json";

        [MenuItem("Tools/Peter28/TalentTreeSystem/创建或打开测试场景")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("请先退出 Play Mode。");
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            EnsureFolder(Root + "/Data");
            TalentTreeAsset asset = AssetDatabase.LoadAssetAtPath<TalentTreeAsset>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<TalentTreeAsset>();
                asset.Data = CreateSampleData();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
            if (AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath) == null)
            {
                TalentTreeStorage.WriteConfiguration(JsonPath, asset.Data);
                AssetDatabase.ImportAsset(JsonPath);
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("TalentTree Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.06f, 0.09f, 0.13f);
            var screen = new GameObject("TalentTreeSystem", typeof(UIDocument));
            UIDocument document = screen.GetComponent<UIDocument>();
            document.panelSettings = CreatePanel();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "/TalentTreeDemo.uxml");
            TalentTreeDemo demo = screen.AddComponent<TalentTreeDemo>();
            demo.ConfigurationAsset = asset;
            demo.JsonConfiguration = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
            demo.InitialPlayerLevel = 1;
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = screen;
            Debug.Log("TalentTreeSystem 测试场景已创建：" + ScenePath);
        }

        [MenuItem("Tools/Peter28/TalentTreeSystem/导出示例 SO 为 JSON")]
        public static void ExportSo()
        {
            TalentTreeAsset asset = AssetDatabase.LoadAssetAtPath<TalentTreeAsset>(AssetPath);
            if (asset == null)
            {
                throw new InvalidOperationException("请先创建测试场景和 SO 配置。");
            }
            TalentTreeStorage.WriteConfiguration(JsonPath, asset.Data);
            AssetDatabase.ImportAsset(JsonPath);
            Debug.Log("已导出天赋树配置：" + JsonPath);
        }

        [MenuItem("Tools/Peter28/TalentTreeSystem/将示例 JSON 导入 SO")]
        public static void ImportJson()
        {
            TalentTreeData candidate = TalentTreeStorage.ReadConfiguration(JsonPath);
            TalentTreeAsset asset = AssetDatabase.LoadAssetAtPath<TalentTreeAsset>(AssetPath);
            if (asset == null)
            {
                throw new InvalidOperationException("请先创建 SO 配置。");
            }
            Undo.RecordObject(asset, "Import TalentTree JSON");
            asset.Data = candidate;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            Debug.Log("JSON 配置已校验并导入 SO。");
        }

        public static TalentTreeData CreateSampleData()
        {
            var data = new TalentTreeData();
            string[] titles = { "初燃", "磨砺", "远行", "聚势", "破阵", "精进", "觉醒", "铸魂", "星轨", "无畏", "天穹", "终焰" };
            string[] offense = { "锋刃训练", "猎手直觉", "穿甲技艺", "破晓之刃", "战意积蓄", "迅捷连击", "弱点洞察", "烈焰锋芒", "星陨冲击", "绝境反击", "裂空之刃", "无尽战意" };
            string[] defense = { "坚韧体魄", "铁壁姿态", "生存本能", "磐石之心", "重甲精通", "复苏呼吸", "守护誓约", "不灭护盾", "大地庇护", "荆棘壁垒", "群星守望", "永恒壁垒" };
            string[] arcane = { "灵能感知", "流光步法", "回响符文", "凝神咏唱", "元素共鸣", "法力泉涌", "秘术穿透", "时序掌握", "奥术潮汐", "星界回响", "灵魂共振", "无限灵光" };
            for (int index = 0; index < titles.Length; index++)
            {
                var tier = new TalentTierData
                {
                    Id = "tier_" + index,
                    Name = "第 " + (index + 1) + " 层 · " + titles[index],
                    TierIndex = index
                };
                tier.Talents.Add(CreateTalent("offense_" + index, offense[index], "刃", "攻击加成", "attack_percent", 1.5f + index * 0.1f));
                tier.Talents.Add(CreateTalent("defense_" + index, defense[index], "盾", "生命加成", "health_percent", 2f + index * 0.1f));
                tier.Talents.Add(CreateTalent("arcane_" + index, arcane[index], "灵", "技能加速", "haste_percent", 1f + index * 0.1f));
                data.Tiers.Add(tier);
                if (index == 1)
                {
                    data.Tiers.Add(CreateMajorTier(10, "初次觉醒", "疾风斩", "圣盾术", "雷霆印记"));
                }
                else if (index == 5)
                {
                    data.Tiers.Add(CreateMajorTier(30, "进阶觉醒", "战神降临", "不屈堡垒", "奥术风暴"));
                }
                else if (index == 11)
                {
                    data.Tiers.Add(CreateMajorTier(60, "终极觉醒", "星陨审判", "永恒守望", "时空裂隙"));
                }
            }
            return data;
        }

        private static TalentData CreateTalent(string id, string name, string symbol, string statLabel, string statId, float amount)
        {
            var talent = new TalentData
            {
                Id = id,
                Name = name,
                Symbol = symbol,
                Description = "每级提升 " + amount.ToString("0.#", global::System.Globalization.CultureInfo.InvariantCulture) + "% " + statLabel + "。",
                Effects = new List<TalentEffectData>
                {
                    new TalentEffectData
                    {
                        StatId = statId,
                        Label = statLabel + " (%)",
                        AmountPerRank = amount
                    }
                }
            };
            return talent;
        }

        private static TalentTierData CreateMajorTier(int level, string title, string offense, string defense, string arcane)
        {
            var tier = new TalentTierData
            {
                Id = "major_" + level,
                Name = "大技能 · " + level + " 级 / " + title,
                RequiredSpentPoints = level,
                RequiredPlayerLevel = level,
                IsMajorSkillRow = true,
                Exclusive = true
            };
            string[] names = { offense, defense, arcane };
            string[] descriptions = { "解锁主动爆发技，对敌人造成范围打击。", "解锁主动守护技，获得护盾与减伤。", "解锁主动奥术技，触发持续法术领域。" };
            string[] symbols = { "斩", "御", "术" };
            for (int index = 0; index < names.Length; index++)
            {
                tier.Talents.Add(new TalentData
                {
                    Id = tier.Id + "_" + index,
                    Name = names[index],
                    Symbol = symbols[index],
                    Description = descriptions[index] + "（演示只记录技能解锁）",
                    MaxRank = 1,
                    PointCostPerRank = 1,
                    Effects = new List<TalentEffectData>
                    {
                        new TalentEffectData
                        {
                            StatId = "skill_" + level + "_" + index,
                            Label = names[index] + " 已解锁",
                            AmountPerRank = 1f
                        }
                    }
                });
            }
            return tier;
        }

        private static PanelSettings CreatePanel()
        {
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1600, 1000);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "/TalentTreeTheme.tss");
            var text = ScriptableObject.CreateInstance<PanelTextSettings>();
            FontAsset font = AssetDatabase.LoadAssetAtPath<FontAsset>("Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Data/UpgradeChinese.asset");
            if (font == null)
            {
                throw new InvalidOperationException("项目中的 UI Toolkit 中文字体资源不存在。");
            }
            text.fallbackFontAssets = new List<FontAsset>
            {
                font
            };
            panel.textSettings = text;
            AssetDatabase.CreateAsset(text, Root + "/Data/TalentTextSettings.asset");
            AssetDatabase.CreateAsset(panel, Root + "/Data/TalentPanel.asset");
            return panel;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = global::System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, global::System.IO.Path.GetFileName(path));
        }
    }
}
