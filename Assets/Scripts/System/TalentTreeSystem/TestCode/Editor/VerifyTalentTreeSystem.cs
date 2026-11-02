using global::System;
using global::System.IO;
using Peter28.System.JsonStorageSystem;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.TalentTreeSystem
{
    public static class VerifyTalentTreeSystem
    {
        [MenuItem("Tools/Peter28/TalentTreeSystem/验证规则与 JSON 读写")]
        public static void RunFromMenu()
        {
            Debug.Log(Run());
        }

        public static string Run()
        {
            TalentTreeData data = TalentTreeDemoBuilder.CreateSampleData();
            string original = JsonStorage.Serialize(data);
            var session = new TalentTreeSession(data);
            Require(session.AvailablePoints == 1, "1 级获得 1 点");
            Require(session.Learn("offense_0", out _), "首层可学习");
            Require(!session.Learn("defense_0", out _), "不允许超支");
            Require(session.SetPlayerLevel(70, out _), "升级至 70 级");
            Require(session.AvailablePoints == 69, "等级奖励没有重复发放");
            Require(session.SetPlayerLevel(70, out _) && session.AvailablePoints == 69, "重复设置等级不增加点数");
            Require(!session.SetPlayerLevel(71, out _), "禁止超过 70 级上限");
            for (int rank = 1; rank < 4; rank++)
            {
                Require(session.Learn("offense_0", out _), "首层投入");
            }
            Require(!session.Learn("offense_1", out _), "投入 4 点时第二层锁定");
            Require(session.Learn("defense_0", out _), "同一普通层可学习多个天赋");
            Require(session.Learn("offense_1", out _), "投入 5 点恰好解锁第二层");
            for (int rank = 4; rank < 8; rank++)
            {
                Require(session.Learn("offense_0", out _), "普通天赋可升至 8 级");
            }
            Require(session.Rank("offense_0") == 8 && !session.Learn("offense_0", out _), "禁止普通天赋升至 9 级");
            Require(Math.Abs(session.Effect("attack_percent") - 13.6f) < 0.001f, "按等级累计天赋效果");
            Require(!session.SetPlayerLevel(1, out _), "降级不能造成超支");
            Require(session.Learn("major_10_0", out _), "10 级大技能可选择");
            Require(!session.Learn("major_10_1", out _), "大技能同行互斥");
            Require(!session.Learn("major_10_0", out _), "大技能最多 1 级");
            SpendPoints(session, 30);
            Require(session.Learn("major_30_1", out _), "投入 30 点后可选择进阶大技能");
            SpendPoints(session, 60);
            Require(session.Learn("major_60_2", out _), "投入 60 点后可选择终极大技能");
            Require(!session.SetPlayerLevel(59, out _), "不能降级绕过已选 60 级技能的等级要求");
            foreach (int milestone in new[] { 10, 30, 60 })
            {
                var gated = new TalentTreeSession(data, milestone - 1);
                SpendPoints(gated, milestone - 1);
                Require(!gated.Learn("major_" + milestone + "_0", out _), "大技能在前一级锁定");
                Require(gated.SetPlayerLevel(milestone, out _), "升级至大技能所需角色等级");
                Require(!gated.Learn("major_" + milestone + "_0", out _), "达到角色等级但投入少 1 点时仍锁定");
                SpendPoints(gated, milestone);
                Require(gated.AvailablePoints == 0 && !gated.Learn("major_" + milestone + "_0", out _), "投入达到门槛但剩余点数不足时不能选择大技能");
                Require(gated.SetPlayerLevel(milestone + 1, out _) && gated.Learn("major_" + milestone + "_0", out _), "升级取得下一点后可学习大技能");
                Require(gated.SpentPoints == milestone + 1 && gated.AvailablePoints == 0, "大技能选择消耗 1 点并计入累计投入");
                string gateBefore = JsonStorage.Serialize(gated.CaptureState());
                Require(!gated.Refund("offense_0", out _) && gateBefore == JsonStorage.Serialize(gated.CaptureState()), "已选大技能阻止投入退到门槛以下");
                Require(gated.Refund("major_" + milestone + "_0", out _) && gated.SpentPoints == milestone && gated.AvailablePoints == 1, "取消大技能返还消耗的 1 点");
                Require(gated.Learn("major_" + milestone + "_1", out _), "取消大技能后可重新选择同行技能");
                var invalidMajor = new TalentTreeState
                {
                    TreeId = data.Id,
                    PlayerLevel = milestone
                };
                invalidMajor.Ranks.Add(new TalentRankData
                {
                    TalentId = "major_" + milestone + "_0",
                    Rank = 1
                });
                gateBefore = JsonStorage.Serialize(gated.CaptureState());
                Require(!gated.RestoreState(invalidMajor, out _) && gateBefore == JsonStorage.Serialize(gated.CaptureState()), "读档不能绕过大技能投入门槛且失败不修改当前状态");
            }
            var restored = new TalentTreeSession(data);
            Require(restored.RestoreState(session.CaptureState(), out _), "合法存档恢复");
            Require(restored.SpentPoints == session.SpentPoints && restored.Rank("major_60_2") == 1, "恢复点数和大技能选择");
            string before = JsonStorage.Serialize(restored.CaptureState());
            TalentTreeState bad = restored.CaptureState();
            bad.Ranks.Add(new TalentRankData
            {
                TalentId = "major_10_1",
                Rank = 1
            });
            Require(!restored.RestoreState(bad, out _) && before == JsonStorage.Serialize(restored.CaptureState()), "拒绝同行多选且不破坏当前进度");
            bad = restored.CaptureState();
            bad.TreeId = "other_tree";
            Require(!restored.RestoreState(bad, out _), "拒绝其他树存档");
            bad = new TalentTreeState
            {
                TreeId = data.Id,
                PlayerLevel = 60
            };
            bad.Ranks.Add(new TalentRankData
            {
                TalentId = "offense_1",
                Rank = 8
            });
            Require(!restored.RestoreState(bad, out _), "不能靠锁定层自己的点数解锁自己");
            bad = session.CaptureState();
            bad.Ranks.Add(new TalentRankData
            {
                TalentId = "offense_0",
                Rank = 1
            });
            Require(!restored.RestoreState(bad, out _), "拒绝重复天赋存档");
            bad = session.CaptureState();
            bad.PlayerLevel = 1;
            Require(!restored.RestoreState(bad, out _), "拒绝点数超支存档");
            session.ResetTalents();
            Require(session.SpentPoints == 0 && session.AvailablePoints == 70, "重置返还全部点数");
            Require(!session.Learn("major_10_2", out _), "重置后大技能重新受投入门槛限制");
            SpendPoints(session, 10);
            Require(session.Learn("major_10_2", out _), "重置后可改选大技能");
            Require(JsonStorage.Serialize(data) == original, "运行时不修改原始配置");
            var custom = TalentTreeDemoBuilder.CreateSampleData();
            custom.PointsPerLevel = 2;
            custom.PointsPerTier = 3;
            custom.NormalTalentMaxRank = 4;
            var customSession = new TalentTreeSession(custom, 4);
            Require(customSession.AvailablePoints == 8, "每级点数可配置");
            for (int rank = 0; rank < 3; rank++)
            {
                Require(customSession.Learn("offense_0", out _), "配置后的点数投入");
            }
            Require(customSession.Learn("defense_1", out _), "层级步长可配置");
            Require(customSession.Learn("offense_0", out _) && !customSession.Learn("offense_0", out _), "普通天赋上限可配置");
            custom.PointsPerTier = 0;
            Require(!TalentTreeValidation.Validate(custom, out _), "拒绝无效解锁步长");
            custom = TalentTreeDemoBuilder.CreateSampleData();
            custom.Tiers[1].Talents[0].Id = custom.Tiers[0].Talents[0].Id;
            Require(!TalentTreeValidation.Validate(custom, out _), "拒绝重复配置 ID");
            custom = TalentTreeDemoBuilder.CreateSampleData();
            custom.Tiers[0].Talents[0].PointCostPerRank = 0;
            Require(!TalentTreeValidation.Validate(custom, out _), "普通天赋不能零消耗");
            custom = TalentTreeDemoBuilder.CreateSampleData();
            custom.Tiers.Find(tier => tier.Id == "major_10").Talents[0].PointCostPerRank = 0;
            Require(!TalentTreeValidation.Validate(custom, out _), "大技能不能零消耗");
            custom = TalentTreeDemoBuilder.CreateSampleData();
            custom.Tiers.Find(tier => tier.Id == "major_10").Talents[0].PointCostPerRank = -1;
            Require(!TalentTreeValidation.Validate(custom, out _), "大技能不能负消耗");
            VerifyStorage(data, restored);
            VerifyRefund(data);
            return "PASS: 70 级上限、等级点数、5 点层级门槛、8 级上限、10/30/60 大技能投入门槛与 1 点消耗、同行互斥、效果、重置、右键降级返还和依赖保护、非法存档拒绝、SO 隔离、可配置规则、JSON 配置和进度读写。";
        }

        private static void SpendPoints(TalentTreeSession session, int target)
        {
            foreach (TalentTierData tier in session.Configuration.Tiers)
            {
                if (tier.IsMajorSkillRow)
                {
                    continue;
                }
                foreach (TalentData talent in tier.Talents)
                {
                    while (session.SpentPoints < target && session.Rank(talent.Id) < session.Configuration.RankLimit(tier, talent))
                    {
                        Require(session.Learn(talent.Id, out _), "准备普通天赋投入：" + talent.Id);
                    }
                    if (session.SpentPoints == target)
                    {
                        return;
                    }
                }
            }
            Require(session.SpentPoints == target, "普通天赋投入达到测试目标");
        }

        private static void VerifyRefund(TalentTreeData data)
        {
            var session = new TalentTreeSession(data, 60);
            int changes = 0;
            session.Changed += delegate
            {
                changes++;
            };
            Require(!session.Refund("unknown", out _) && !session.Refund("offense_0", out _), "未知或未学习天赋不能退点");
            Require(changes == 0 && session.AvailablePoints == 60, "失败退点不会修改状态或发出变更事件");
            Require(session.Learn("offense_0", out _), "准备退点天赋");
            changes = 0;
            Require(session.Refund("offense_0", out _), "1 级天赋可以退回 0 级");
            Require(session.Rank("offense_0") == 0 && session.AvailablePoints == 60 && session.Effect("attack_percent") == 0f, "退点同步恢复点数和移除效果");
            Require(changes == 1 && session.CaptureState().Ranks.Count == 0, "成功退点只通知一次且移除零等级记录");
            Require(!session.Refund("offense_0", out _), "不能降到负等级");
            for (int index = 0; index < 5; index++)
            {
                Require(session.Learn("offense_0", out _), "准备低层投入");
            }
            Require(session.Learn("offense_1", out _), "准备依赖低层的高层天赋");
            string before = JsonStorage.Serialize(session.CaptureState());
            changes = 0;
            Require(!session.Refund("offense_0", out _), "高层不能依靠自身投入维持解锁");
            Require(before == JsonStorage.Serialize(session.CaptureState()) && changes == 0, "依赖检查失败不会减少等级或返还点数");
            Require(session.Refund("offense_1", out _) && session.Refund("offense_0", out _), "先退高层再退低层");
            Require(!session.TierUnlocked(session.Configuration.Tiers[1]), "低于 5 点后重新锁定第二层");
            SpendPoints(session, 10);
            Require(session.Learn("major_10_0", out _) && session.Refund("major_10_0", out _) && session.Learn("major_10_1", out _), "大技能退回后可以选择同行另一技能");
            var restored = new TalentTreeSession(data);
            TalentTreeState saved = session.CaptureState();
            Require(restored.RestoreState(saved, out _), "退点后的存档仍可恢复");
            string snapshotBefore = JsonStorage.Serialize(session.CaptureState());
            saved.Ranks[0].Rank = 99;
            saved.PlayerLevel = 1;
            Require(snapshotBefore == JsonStorage.Serialize(session.CaptureState()), "修改快照不会修改运行时进度");
            Require(snapshotBefore == JsonStorage.Serialize(restored.CaptureState()) && restored.SpentPoints == session.SpentPoints, "修改已读取的存档不会修改恢复后的进度");
            Require(restored.Refund("major_10_1", out _) && restored.SpentPoints == session.SpentPoints - 1 && restored.AvailablePoints == session.AvailablePoints + 1, "读档后取消大技能返还 1 点并更新累计投入");
            restored.ResetTalents();
            Require(restored.SpentPoints == 0 && restored.AvailablePoints == 60 && restored.Rank("offense_0") == 0, "重置清空运行时等级并返还点数");
            Require(restored.Learn("offense_0", out _) && restored.SpentPoints == 1, "重置后可重新按 ID 学习");
            var priced = TalentTreeDemoBuilder.CreateSampleData();
            priced.Tiers[0].Talents[0].PointCostPerRank = 3;
            var pricedSession = new TalentTreeSession(priced, 10);
            Require(pricedSession.Learn("offense_0", out _) && pricedSession.AvailablePoints == 7, "按配置消耗 3 点");
            Require(pricedSession.Refund("offense_0", out _) && pricedSession.AvailablePoints == 10, "退点返还配置的实际消耗");
        }

        private static void VerifyStorage(TalentTreeData data, TalentTreeSession session)
        {
            string folder = Path.Combine(Application.temporaryCachePath, "TalentTreeVerification_" + Guid.NewGuid().ToString("N"));
            string configPath = Path.Combine(folder, "config.json");
            string statePath = Path.Combine(folder, "state.json");
            try
            {
                TalentTreeStorage.WriteConfiguration(configPath, data);
                TalentTreeStorage.WriteConfiguration(configPath, data);
                Require(TalentTreeStorage.ReadConfiguration(configPath).Tiers.Count == 15, "配置 JSON 新建、覆盖和读回");
                TalentTreeStorage.SaveProgress(statePath, session);
                var target = new TalentTreeSession(data);
                Require(TalentTreeStorage.LoadProgress(statePath, target, out _), "进度文件读回");
                Require(target.SpentPoints == session.SpentPoints, "文件恢复点数一致");
                File.WriteAllText(statePath, "{bad json}");
                string before = JsonStorage.Serialize(target.CaptureState());
                Require(!TalentTreeStorage.LoadProgress(statePath, target, out _), "拒绝损坏 JSON");
                Require(before == JsonStorage.Serialize(target.CaptureState()), "损坏 JSON 不影响当前进度");
                Require(!JsonStorage.TryRead(Path.Combine(folder, "missing.json"), out TalentTreeState missing, out _), "缺失文件返回可处理错误");
                Require(TalentTreeStorage.ParseConfiguration(JsonStorage.Serialize(data)).Name == data.Name, "JSON 中文往返");
            }
            finally
            {
                if (File.Exists(configPath))
                {
                    File.Delete(configPath);
                }
                if (File.Exists(statePath))
                {
                    File.Delete(statePath);
                }
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder);
                }
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException("TalentTreeSystem 验证失败：" + message);
            }
        }
    }
}
