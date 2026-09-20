# 潮汐钓场 · 钓鱼增量原型

打开 `TestCode/FishingDemo.unity`，点击 Unity 的 Play，然后选择「抛竿出发」。也可以通过 `Tools > Peter28 > Fishing > Open demo` 打开。

## 操作

| 操作 | 效果 |
| --- | --- |
| 鼠标移动 | 在水下移动鱼钩 |
| 按住鼠标左键 | 吸引范围内最近的一条鱼，填满咬钩进度后钓起 |
| Space | 钓鱼时换饵；在码头或结算页开始下一轮 |
| R / Esc / 收竿按钮 | 提前结束，出售本轮全部渔获 |
| M / 声音按钮 | 开关提示音 |
| U / 成长图按钮 | 码头或结算后打开升级树；树中 U / Esc 返回 |

抛竿动画结束后开始耗能。每轮有当前鱼饵和 **2 份备用鱼饵**，每份 100 能量。能量会自然消耗，按住左键诱鱼时额外消耗，钓起鱼时再扣除该鱼的咬钩消耗。提前换饵会丢弃当前余量。当前能量归零且还有备用饵时，必须手动按 Space；最后一份能量耗尽时自动结束。能量剩余不足一次咬钩消耗时，允许钓起最后一条鱼，然后能量归零。

本轮渔获只有在收竿后才兑换为金币。金币和升级会在结算、购买时保存；本轮未结算的渔获不保存。首次进度为 0 金币。

## 首版内容

- 固定正交侧视镜头，水面位置为视口高度 0.8，上方 20% 岸上、下方 80% 水下。
- 六种鱼按深度分布，价值依次为 8、12、18、25、36、50 金币；深水鱼咬钩较慢、耗饵更多。
- 四条升级路线：每级咬钩耗能乘 0.88；每级钓鱼速度增加 0.22 倍；最多 3 位自动钓手；每级诱鱼半径增加 0.3。
- 自动钓手以玩家基础速度的 65% 钓鱼，使用诱鱼半径的 80%，咬钩与玩家共享能量，统计独立贡献；同一条鱼不会同时分配给多个鱼钩。
- 单轮结算、重复出竿、鱼群重生、抛竿动画、咬钩进度、收益飘字、水草与气泡动画、合成提示音。
- 工坊改为从中心发散的 17 节点成长图，支持多级前置、章节条件和交叉路线。金币不足、条件未满足或满级时禁止购买。
- 能量容量和备用鱼饵可通过额外分支提升；上述 100 能量与 2 份备用饵为初始值。

## 策划编辑升级树

退出 Play Mode 后，双击 `TestCode/Data/FishingUpgradeTree.asset`，或打开 `Tools > Peter28 > Fishing > 安装或打开节点升级树`。拖动布局，右侧修改内容，点击「+ 后继」追加节点，点击「连接 →」关联现有节点，支持自动保存与撤销/重做。

详细操作、条件组合和效果键见 [升级树说明](../UpgradeTreeSystem/README.md)。游戏直接读取这份资源，无须重新生成场景。重建钓鱼演示也会保留已有树配置。

当前用 **完成 3 轮到第 2 章、完成 8 轮到第 3 章** 演示章节解锁，并未编写完整剧情。`FishingBalance.asset` 的 `AdvanceDemoChapters` 可以关闭自动推进。正式剧情通过 `FishingGame.ReachStoryChapter(int)` 和 `CompleteStoryFlag(string)` 设置进度并保存。

## 数据与扩展

| 位置 | 用途 |
| --- | --- |
| `Runtime/FishingSession.cs` | 与视图分离的资源、结算和升级规则 |
| `Runtime/FishingGame.cs` | 输入、鱼群分配、自动钓手与玩法连接 |
| `Runtime/FishingFishView.cs` | 鱼的移动、咬钩表现和重生 |
| `TestCode/Data/FishingBalance.asset` | 能量、备用饵、鱼群数量、基础范围 |
| `TestCode/Data/FishingUpgradeTree.asset` | 17 个可编辑节点、位置、条件、价格和效果 |
| `TestCode/Data/Fish0.asset` 至 `Fish5.asset` | 六种鱼的价值、耗能、速度、深度和外观 |
| `TestCode/Fish.prefab` | 鱼的视图预制体 |
| `TestCode/Art/` | 本原型的 2D 美术与独立中文 TMP 字库 |

第一版专注一个海湾内的完整增长循环，没有离线收益、区域解锁、任务或背包容量。美术为程序绘制的 2D 占位资源，后续可继续细化。

替换为 **3D 模型、2D 显示** 时，保留 `FishingSession`、XY 平面移动规则和正交相机，将 `FishingFishView` 的 `Body` 显示部分改为模型子物体及朝向控制；岸上与水下物件也可以逐步换成模型。现阶段 Body 仍使用 SpriteRenderer，尚未实现 3D 模型适配器。

存档使用本机 PlayerPrefs 键 `Peter28.FishingSystem.Progress.v1`，不影响其他系统。需要重新体验首轮时，仅删除此键即可。

旧版四项升级保留为基础加成，新的节点购买在其上叠加，旧等级不会自动映射为已购买节点。新存档按稳定节点 ID 记录等级；移动、改名与节点排序不会影响进度。

## 验证与维护

- `Tools > Peter28 > Fishing > Verify rules`：检查资源消耗、换饵边界、自动结束、结算幂等、升级价格/上限和存档序列化。
- `Tools > Peter28 > Fishing > 验证节点升级效果`：检查六类效果实际生效、购买阶段限制、计数/章节门槛、旧存档和重新加载。
- 在新打开的演示 Play Mode 中运行 `VerifyFishingSystem.RunPlayIntegration()`：检查实际场景引用、按钮连接、鱼的捕获/重生、钓手捕获、金币和装备保存。验证会恢复原有存档；运行后退出 Play Mode 即可恢复干净场景。
- 在新打开的演示 Play Mode 中运行 `VerifyFishingInput.Run()`：注入临时 Input System 设备，验证鼠标移动、按住左键捕获、Space 抛竿/换饵和 R 收竿；结束后移除测试设备并恢复存档。需要 Game 视图获得焦点。
- `Tools > Peter28 > Fishing > Create or rebuild demo`：重新生成本系统演示场景和美术。要求先保存当前场景并退出 Play Mode；重建会覆盖演示场景布局，已有鱼种和玩法数值保留。

设计参考：[Shelldiver 官方 Steam 页面](https://store.steampowered.com/app/3862670/Shelldiver/)。此原型借鉴短轮次采集、出售与升级循环，操作对象改为鱼钩。
