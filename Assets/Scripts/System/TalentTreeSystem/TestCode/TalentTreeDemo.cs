using global::System;
using Peter28.System.JsonStorageSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Peter28.System.TalentTreeSystem
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class TalentTreeDemo : MonoBehaviour
    {
        public TalentTreeAsset ConfigurationAsset;
        public TextAsset JsonConfiguration;
        public bool StartFromJson;
        public int InitialPlayerLevel = 1;
        public string ConfigurationFileName = "TalentTreeSystem.config.json";
        public string ProgressFileName = "TalentTreeSystem.progress.json";

        private VisualElement root;
        private ScrollView treeView;
        private Label levelLabel;
        private Label pointLabel;
        private Label spentLabel;
        private Label statusLabel;
        private Label sourceLabel;
        private Label effectLabel;
        private Label ruleLabel;
        private TalentTreeSession session;
        private string sourceName;

        public TalentTreeSession Session
        {
            get
            {
                return session;
            }
        }

        public string ConfigurationPath
        {
            get
            {
                return JsonStorage.PersistentPath(ConfigurationFileName);
            }
        }

        public string ProgressPath
        {
            get
            {
                return JsonStorage.PersistentPath(ProgressFileName);
            }
        }

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            GetComponent<UIDocument>().visualTreeAsset.CloneTree(root);
            levelLabel = root.Q<Label>("levelLabel");
            pointLabel = root.Q<Label>("pointLabel");
            spentLabel = root.Q<Label>("spentLabel");
            statusLabel = root.Q<Label>("statusLabel");
            sourceLabel = root.Q<Label>("sourceLabel");
            effectLabel = root.Q<Label>("effectLabel");
            ruleLabel = root.Q<Label>("ruleLabel");
            treeView = root.Q<ScrollView>("treeView");
            root.Q<Button>("levelOne").clicked += delegate
            {
                ChangeLevel(1, true);
            };
            root.Q<Button>("levelFive").clicked += delegate
            {
                ChangeLevel(5, true);
            };
            root.Q<Button>("levelTen").clicked += delegate
            {
                ChangeLevel(10, false);
            };
            root.Q<Button>("levelThirty").clicked += delegate
            {
                ChangeLevel(30, false);
            };
            root.Q<Button>("levelSixty").clicked += delegate
            {
                ChangeLevel(session.Configuration.MaxPlayerLevel, false);
            };
            root.Q<Button>("resetButton").clicked += Reset;
            root.Q<Button>("sourceSo").clicked += LoadSo;
            root.Q<Button>("sourceJson").clicked += LoadExampleJson;
            root.Q<Button>("exportConfig").clicked += ExportConfiguration;
            root.Q<Button>("loadConfig").clicked += LoadConfigurationFile;
            root.Q<Button>("saveProgress").clicked += SaveProgress;
            root.Q<Button>("loadProgress").clicked += LoadProgress;
            if (StartFromJson)
            {
                LoadExampleJson();
            }
            else
            {
                LoadSo();
            }
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.Changed -= Refresh;
            }
        }

        private void ReplaceSession(TalentTreeData data, string source)
        {
            var candidate = new TalentTreeSession(data, InitialPlayerLevel);
            if (session != null)
            {
                session.Changed -= Refresh;
            }
            session = candidate;
            sourceName = source;
            session.Changed += Refresh;
            Refresh();
            Message("配置已加载，测试进度重置为初始等级。", false);
        }

        public void ChangeLevel(int value, bool relative)
        {
            if (session == null)
            {
                return;
            }
            int target = relative ? Mathf.Min(session.PlayerLevel + value, session.Configuration.MaxPlayerLevel) : value;
            bool success = session.SetPlayerLevel(target, out string reason);
            Message(reason, !success);
        }

        public void Learn(string id)
        {
            if (session == null)
            {
                return;
            }
            bool success = session.Learn(id, out string reason);
            Message(success ? "天赋已学习；效果和可用点数已更新。" : reason, !success);
        }

        public void Refund(string id)
        {
            if (session == null)
            {
                return;
            }
            bool success = session.Refund(id, out string reason);
            Message(reason, !success);
        }

        private void Reset()
        {
            if (session == null)
            {
                return;
            }
            session.ResetTalents();
            Message("所有投入点数已退还。角色等级保留，可重新选择大技能。", false);
        }

        public void LoadSo()
        {
            Execute(delegate
            {
                if (ConfigurationAsset == null)
                {
                    throw new InvalidOperationException("请绑定 SO 配置。 ");
                }
                ReplaceSession(ConfigurationAsset.Data, "ScriptableObject");
            });
        }

        public void LoadExampleJson()
        {
            Execute(delegate
            {
                if (JsonConfiguration == null)
                {
                    throw new InvalidOperationException("请绑定示例 JSON。 ");
                }
                ReplaceSession(TalentTreeStorage.ParseConfiguration(JsonConfiguration.text), "JSON 示例");
            });
        }

        public void ExportConfiguration()
        {
            Execute(delegate
            {
                TalentTreeStorage.WriteConfiguration(ConfigurationPath, session.Configuration);
                Message("已导出配置：" + ConfigurationPath, false);
            });
        }

        public void LoadConfigurationFile()
        {
            Execute(delegate
            {
                ReplaceSession(TalentTreeStorage.ReadConfiguration(ConfigurationPath), "JSON 文件");
                Message("已加载配置文件：" + ConfigurationPath, false);
            });
        }

        public void SaveProgress()
        {
            Execute(delegate
            {
                TalentTreeStorage.SaveProgress(ProgressPath, session);
                Message("已保存角色等级和天赋投入：" + ProgressPath, false);
            });
        }

        public void LoadProgress()
        {
            Execute(delegate
            {
                bool success = TalentTreeStorage.LoadProgress(ProgressPath, session, out string message);
                Message(message, !success);
            });
        }

        private void Execute(Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                Message(exception.Message, true);
            }
        }

        private void Message(string message, bool error)
        {
            statusLabel.text = message;
            statusLabel.EnableInClassList("error", error);
        }

        private void Refresh()
        {
            TalentTreeData data = session.Configuration;
            root.Q<Label>("treeTitle").text = data.Name;
            levelLabel.text = session.PlayerLevel.ToString("00") + " / " + data.MaxPlayerLevel;
            pointLabel.text = session.AvailablePoints.ToString("00");
            spentLabel.text = "已投入 " + session.SpentPoints + " / 共获得 " + data.EarnedPoints(session.PlayerLevel) + " 点";
            sourceLabel.text = sourceName;
            ruleLabel.text = "每级 +" + data.PointsPerLevel + " 点 · 每投入 " + data.PointsPerTier + " 点解锁一层\n普通天赋最高 " + data.NormalTalentMaxRank + " 级 · 大技能同行互斥";
            var effects = new global::System.Text.StringBuilder();
            var seen = new global::System.Collections.Generic.HashSet<string>();
            foreach (TalentTierData tier in data.Tiers)
            {
                foreach (TalentData talent in tier.Talents)
                {
                    foreach (TalentEffectData effect in talent.Effects)
                    {
                        if (seen.Add(effect.StatId) && session.Effect(effect.StatId) != 0f)
                        {
                            effects.AppendLine(effect.Label + "  +" + session.Effect(effect.StatId).ToString("0.##"));
                        }
                    }
                }
            }
            effectLabel.text = effects.Length > 0 ? effects.ToString() : "尚未分配天赋\n选择左侧卡片开始构筑。";
            Vector2 offset = treeView.scrollOffset;
            treeView.Clear();
            foreach (TalentTierData tier in data.Tiers)
            {
                AddTier(tier);
            }
            treeView.scrollOffset = offset;
            root.Q<Button>("levelOne").SetEnabled(session.PlayerLevel < data.MaxPlayerLevel);
            root.Q<Button>("levelFive").SetEnabled(session.PlayerLevel < data.MaxPlayerLevel);
        }

        private void AddTier(TalentTierData tier)
        {
            bool unlocked = session.TierUnlocked(tier);
            var section = new VisualElement();
            section.AddToClassList("tier");
            section.EnableInClassList("major-tier", tier.IsMajorSkillRow);
            section.EnableInClassList("locked-tier", !unlocked);
            var heading = new VisualElement();
            heading.AddToClassList("tier-heading");
            var name = new Label(tier.Name);
            name.AddToClassList("tier-title");
            heading.Add(name);
            int threshold = session.Configuration.RequiredPoints(tier);
            string requirements = "投入 " + threshold + " 点";
            if (tier.RequiredPlayerLevel > 1)
            {
                requirements += " · 角色 " + tier.RequiredPlayerLevel + " 级";
            }
            if (tier.Exclusive)
            {
                requirements += " · 同行选一";
            }
            var gate = new Label((unlocked ? "已解锁  /  " : "未解锁  /  ") + requirements);
            gate.AddToClassList("tier-gate");
            heading.Add(gate);
            section.Add(heading);
            var cards = new VisualElement();
            cards.AddToClassList("cards");
            foreach (TalentData talent in tier.Talents)
            {
                string id = talent.Id;
                var card = new Button(delegate
                {
                    Learn(id);
                });
                card.name = "talent-" + id;
                card.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (evt.button != 1)
                    {
                        return;
                    }
                    evt.StopImmediatePropagation();
                    Refund(id);
                }, TrickleDown.TrickleDown);
                card.AddToClassList("talent-card");
                bool canLearn = session.CanLearn(id, out string reason);
                card.EnableInClassList("available", canLearn);
                card.EnableInClassList("invested", session.Rank(id) > 0);
                card.tooltip = "左键增加 1 级，右键减少 1 级并返还点数。\n" + reason;
                var title = new Label(talent.Symbol + "   " + talent.Name);
                title.AddToClassList("talent-name");
                card.Add(title);
                var description = new Label(talent.Description);
                description.AddToClassList("talent-description");
                card.Add(description);
                int limit = session.Configuration.RankLimit(tier, talent);
                var rankLabel = new Label(session.Rank(id) + " / " + limit + " 级   ·   " + talent.PointCostPerRank + " 点 / 级");
                rankLabel.AddToClassList("talent-rank");
                card.Add(rankLabel);
                var ranks = new VisualElement();
                ranks.AddToClassList("rank-track");
                for (int rank = 0; rank < limit; rank++)
                {
                    var mark = new VisualElement();
                    mark.AddToClassList("rank-mark");
                    mark.EnableInClassList("filled", rank < session.Rank(id));
                    ranks.Add(mark);
                }
                card.Add(ranks);
                cards.Add(card);
            }
            section.Add(cards);
            treeView.Add(section);
        }
    }
}
