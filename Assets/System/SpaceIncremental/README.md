# Salvage Protocol：星际增量游戏第一阶段

先阅读 [系统设计与缺口](Architecture.md) 和 [Groove Core 逆向阅读记录](ReverseEngineeringNotes.md)。前者回答现有系统能做什么、为什么复用、缺什么以及 ECS 的使用边界；后者区分原生逻辑证据、反射字段线索和尚未恢复的规则。

本阶段已实现可玩的“出航 → 战斗打捞 → 返航出售 → 永久改装 → 再出航”闭环。它采用原创程序战机网格，没有导入原游戏美术或反编译实现。借鉴 Shelldiver 的短轮收集成长，用 Groove Core 的集中模拟、邻域网格和批量表现思路支撑敌群。

## 运行

打开 `TestCode/SpaceIncremental.unity`，点击 Play。也可使用菜单 `Tools > Peter28 > Space Incremental > Open demo`。

| 输入 | 功能 |
| --- | --- |
| Space / 开始出航按钮 | 在船坞出航 |
| WASD / 方向键 | 移动，斜向归一化，限制在导航圆内 |
| 自动武器 | 自动瞄准附近敌机，子弹实际命中后结算伤害 |
| R / Esc / 返航出售按钮 | 主动返航；保存失败时重试结算 |
| 船坞改装按钮 | 花费 CR 永久升级；僚机需磁轨炮 2 级和完成 2 次出航 |

初始燃料 55 秒、船体 100、货舱 24 格。三种敌机有不同血量、速度、半径与残骸价值。击毁后自动打捞，每架占一格；满仓后额外击毁只计击杀。主动返航或燃料耗尽出售全部货物；船体耗尽紧急救援保留一半价值。第一轮磁轨炮升级把伤害从 12 提升到 16，使普通敌机由两发变为一发。

燃料按真实帧时间消耗；战斗最多每帧追赶 8 个 1/60 秒子步，多余战斗时间丢弃以避免卡顿后的无限追帧。此时不会补发额外战斗奖励。暂停编辑器 Play Mode 会暂停更新；这不是离线收益。

## 系统实际接入

- `UpgradeTreeRules/State`：8 个配置节点（含免费核心），支持价格增长、稳定 ID 和僚机前置门槛；7 条永久改装路线。
- `EventSystem`：领域状态通知，HUD 最多每 0.1 秒刷新；没有逐敌机事件。
- `JsonStorage`：版本校验、原子写入、上一合法版本备份、损坏恢复和未来版本保护。
- `SpaceCombatWorld`：真正的独立 Entities World，主线程集中模拟；二维网格、快照分离、相对移动扫掠碰撞、死亡去重、容量与延迟清理。
- `SpaceFleetRenderer`：按敌型批次提交实例，无逐敌机/逐弹体 GameObject；每批保守限制 500，避免默认矩阵数据下的实例数上限。
- `SpaceSession`：燃料、货舱、船体、结算、永久交易；先保存候选快照，成功后再提交状态，失败不部分扣钱。

ECSExample 提供已安装 Entities 的基础；新的 Combat 没有依赖其演示 UI。SwarmDemo 提供弹体职责拆分思路，未直接复用其 DemoGame 耦合接口。当前没有 Jobs/Burst 并行、Entities Graphics 或性能保证。

## 配置与存档

`TestCode/Data/SpaceBalance.asset` 控制基础消耗、移动、武器与敌群容量。`SpaceUpgradeTree.asset` 控制永久改装，可使用既有升级树编辑器编辑，节点 ID 已进入存档，不应随意更名。

存档仅包含永久进度，文件名为 `space-incremental-progress-v1.json`，目录为 `Application.persistentDataPath`，备份后缀 `.bak`。它独立于钓鱼 PlayerPrefs。出航中途退出会失去未结算货舱；未来版本或主备份均损坏时拒绝静默清空。第一阶段沿用受检 int 经济，尚非正式大数系统。

生成工具只覆盖本测试场景，已存在的配置/升级树/网格/材质不会重置；在编辑器中新建附加场景后保存并关闭，不保存或覆盖当前其他场景。重新打开前需保存当前未保存场景。

```powershell
unity command eval 'Peter28.System.SpaceIncremental.SpaceDemoBuilder.Build();' --project-path G:/src/Unity6/PrototypeTesting --format json
unity command eval 'Peter28.System.SpaceIncremental.SpaceDemoBuilder.Open();' --project-path G:/src/Unity6/PrototypeTesting --format json
```

## 验证与后续

领域和战斗检查可在 Edit Mode 执行，集成检查在本场景 Play Mode 执行；集成验证使用唯一临时存档和独立 World，不改玩家进度。

```powershell
unity command eval 'return Peter28.System.SpaceIncremental.VerifySpaceSession.Run();' --format json
unity command eval 'return Peter28.System.SpaceIncremental.VerifySpaceCombat.Run();' --format json
unity command eval 'return Peter28.System.SpaceIncremental.VerifySpaceIntegration.Run();' --format json
```

实际运行结果见 [验证记录](TestCode/Verification.md)。

下一步先做稳定资源 ID、多资源货舱/钱包、星域解锁和统一属性来源，然后补装备、任务、自动化与存档迁移。离线产出、重置成长、节奏编排、遗物商店、Boss、音效和正式美术尚未实现。钓鱼的改进建议已记录在 Architecture，本次未修改钓鱼玩法。
