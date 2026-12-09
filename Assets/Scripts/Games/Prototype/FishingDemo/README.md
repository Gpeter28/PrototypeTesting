# 潮汐钓场 · 钓鱼增量原型

打开 `TestCode/FishingDemo.unity`，点击 Unity 的 Play 进入「潮汐小镇」。走到左侧工坊升级，走到右侧码头开始钓鱼；也可以直接点击建筑上方的地点按钮。通过 `Tools > Peter28 > Fishing > Open demo` 可快速打开场景。

首次运行会开启「初次出海」教程：点击码头上船，在高亮水域按住左键钓起一尾练习鱼，再点击收竿出售渔获。教程只接受当前步骤的目标和「跳过教程」，等待期间不消耗鱼饵，自动钓手会等到教程结束再参与。回到小镇后可点「重看教程」，已有金币与升级会保留。

## 操作

| 操作 | 效果 |
| --- | --- |
| A / D 或 ← / → | 小镇里左右移动，自动转向并播放步态 |
| 点击小镇地面 | 自动走到点击位置；手动移动或 Esc 可取消 |
| E / 底部互动按钮 | 在工坊附近打开科技树，在码头附近开始钓鱼 |
| 点击工坊 / 码头标签 | 自动走到地点并互动 |
| 鼠标移动 | 在水下移动鱼钩 |
| 按住鼠标左键 | 吸引范围内最近的一条鱼，填满咬钩进度后钓起 |
| Space | 水下换饵；小镇中自动走到码头并开始下一轮 |
| R / Esc / 收竿按钮 | 提前结束，出售本轮全部渔获 |
| M / 声音按钮 | 切换声音并立即保存，与石誓城共用静音偏好 |
| U | 小镇中自动走到工坊并打开科技树；树中 U / Esc 返回原位置 |
| F / 持续诱鱼按钮 | 本轮开启/关闭持续诱鱼，移动鼠标即可寻找目标 |
| B / 自动换饵按钮 | 切换自动换饵并立即保存，默认关闭。首次加载会继承旧存档的偏好 |

抛竿动画结束后开始耗能。每轮有当前鱼饵和 **2 份备用鱼饵**，每份 100 能量。能量会自然消耗，有目标且正在诱鱼时额外消耗，钓起鱼时再扣除该鱼的咬钩消耗。没有目标时不扣额外诱鱼能量。提前换饵会丢弃当前余量。当前能量归零且还有备用饵时，手动模式需按 Space；开启自动换饵后等待 0.45 秒使用一份备用饵。最后一份能量耗尽时自动结束。能量剩余不足一次咬钩消耗时，允许钓起最后一条鱼，然后能量归零。

## 小镇试玩版 · 2026-12-02

成长流程改为 **小镇工坊升级 → 步行到码头 → 钓鱼 → 售出渔获并返回小镇**。参考 [Shelldiver 官方介绍](https://store.steampowered.com/app/3862670/Shelldiver/) 的村镇经营、装备升级与再次出发结构；这里采用现有钓鱼原型的卡通画风和独立素材。

- 一屏横向 2D 海边小镇，左侧工坊、右侧码头，中间为短步道。默认两点间约 3 秒，鼠标地点按钮与 U / Space 可以自动行走。民居和灯塔目前为场景装饰。
- 新增渔夫四帧走路、转向、待机呼吸与脚下阴影。角色被限制在步道范围内，暂不加入跳跃或纵向移动。
- 靠近建筑时地点标签变亮，底部出现金色互动提示。科技树打开时停止移动，屏蔽出海快捷键；关闭后保留小镇位置。
- 工坊直接使用已有 21 节点成长图，所有鱼群、装备和钓手效果及策划编辑能力保留。金币和等级沿用原存档，购买入口限定在工坊附近。
- 主动收竿和鱼饵耗尽都会先按原规则结算，再回到码头旁。左下角显示实际售鱼收入、尾数、时间与收益速率，7 秒后淡出；可立即再次出海。
- 小镇内不推进钓鱼能量或计时。沿用同一 `FishingGame` / `FishingSession`；切换两台相机与 HUD，无须加载另一场景，也不重复创建小镇对象。钓鱼镜头仍保持上 20% 岸上、下 80% 水下。

`FishingTown` 组件可调整 `WalkSpeed`、工坊/码头位置、交互距离、步道高度和左右边界。`TestCode/Editor/FishingTownBuilder.cs` 安装资源与场景引用，`Tools > Peter28 > Fishing > 安装或选择小镇` 可刷新小镇美术并保留已有移动参数和界面布局；重建原型也会安装小镇。美术与生成规格见 [Town 资源说明](TestCode/Art/Town/README.md)。

已通过 `VerifyFishingTown.Run()`：键盘/鼠标移动、边界、步态、工坊按钮、真实科技树购买与保存、界面输入隔离、码头快捷键、收竿收入、升级后再出发、耗尽回镇及对象数稳定。原 `RunPlayIntegration()` 和 `VerifyFishingInput.Run()` 也通过；测试恢复原玩家存档。另在正常帧更新下完成点击工坊与码头的往返并记录实际捕获后的售鱼提示。

实际画面：`TestCode/FishingTownPreview.png`、`FishingTownWorkshopPreview.png`、`FishingTownReturnPreview.png`。当前为编辑器内的小镇试玩增量，未制作独立构建，尚未加入 NPC 任务和建筑经营。

本轮使用 Unity 技能 `craft-game-floors` 的 `playable-loop.md`、`art-direction.md`、`visual-scorecard.md`，以及 `create-ui` 的 uGUI 指南；按本项目 Unity 6000.6 与现有 Canvas 结构实施，不采用指南中 6000.7 的新 UI API。核对了安装包中的 `UICanvas.md`、`script-CanvasScaler.md`、`class-RectTransform.md`，以及 [runInBackground](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Application-runInBackground.html) / [LoadScene](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/SceneManagement.SceneManager.LoadScene.html) 文档。现有会话负责状态，因此往返不使用场景重载。2D 使用统一描边和精灵，不套用 3D 灯光流程。

画面复核：首轮发现材质串图和背景缩放留边，改为每张贴图独立材质、按实际导入宽度设置比例，并加强空闲提示的对比度。修正后复核常规视角、角色近景、工坊与结算提示：

- palette discipline: 4/5 — 沿用青蓝、奶油、珊瑚红与金色，画面无默认灰材质。
- style uniformity: 4/5 — 角色与小镇均为圆润描边卡通；首轮串图问题已修复。
- outline discipline: 4/5 — 2D 角色、建筑与道具采用深色轮廓。
- silhouette: 4/5 — 薄荷绿帽和黄色雨衣在实际镜头中可辨，四帧步态与朝向正常。
- UI intentionality: 4/5 — 地点标签、金币、快捷键与互动提示分区明确，无文字裁切。
- feedback visibility: 4/5 — 附近建筑变色、金色提示、科技树购买反馈和售鱼收入均可见。

## 手感优化试玩版 · 2026-12-02

- 抛竿从 1.05 秒缩短到 0.65 秒；鱼钩采用短阻尼追随，最大移动速度从 12 提升到 32。
- 范围内优先保持当前目标，亮圈标记目标鱼；底栏显示鱼名、价值和咬钩百分比。
- 松手/短暂脱离提供 0.35 秒进度宽限，之后缓慢衰减，仍需要持续诱鱼才能钓起。
- 钓起时鱼向钩收拢并缩小，鱼钩弹动，鱼名与金币飘字弹出；能量条平滑过渡，20% 余量时提示。
- F 持续诱鱼每轮重置为关；B 自动换饵保存偏好，且仍受备用饵数量限制。指针停在按钮上时不诱鱼，失焦时暂停玩法与能量消耗。
- 右侧显示当前可推进的最低价升级及差额，计入本轮未结算渔获，但金币仍需收竿才能消费。

手感参数集中在 `FishingBalance.asset` 的「操作手感」分组。此次是手感与操作的小步优化，没有加入新鱼种/新区域。

参考 [Shelldiver](https://store.steampowered.com/app/3862670/Shelldiver/) 与 [A Game About Digging A Hole](https://store.steampowered.com/app/3244220/A_Game_About_Digging_A_Hole/) 的采集—出售—升级循环，本轮侧重减少输入疲劳、明确当前目标和下一步收益。具体输入与数值为本原型的试验设计。

实现检查参考 Unity `craft-game-floors/references/game-feel.md` 与 `visual-scorecard.md` 的手感验证部分，以及 Unity 6000.6 [SmoothDamp](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Vector3.SmoothDamp.html) / [unscaledDeltaTime](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Time-unscaledDeltaTime.html) 文档。此次不涉及 3D 光照及完整成品构建。

本轮渔获只有在收竿后才兑换为金币。金币和升级会在结算、购买时保存；本轮未结算的渔获不保存。首次进度为 0 金币。

## 卡通美术试玩版 · 2026-12-02

- 六种鱼换为圆润、大眼睛、深色描边与分层明暗的卡通精灵；仍使用各鱼种原有的大小和玩法数值。
- 岸边换为渔夫、小屋和木码头插画；水下使用青蓝渐变、柔和光束和圆润珊瑚。岸上 20% / 水下 80% 的布局不变。
- 面板和按钮采用海军蓝、奶油色与暖金色，增加圆角、轮廓和升级目标底板；成长图使用独立主题，策划编辑与条件规则不变。
- `TestCode/Art/Cartoon/CartoonFish.png` 与 `CartoonBay.png` 为本轮生成的美术。鱼使用独立 `Sprites/Default` 材质，背景使用下述卡通水面 Shader；这是 2D 插画版，尚未采用 3D 模型或 Toon Shader。
- `FishingCartoonBackdrop` 将背景分成岸边和水下两层，并随相机宽度适配；鱼竿出线点随背景定位。动态鱼群、气泡、鱼钩与捕获反馈仍独立运行。
- `FishingCartoonArt.Apply(game)` 可在编辑模式重新应用美术；重建演示时也会调用。原有几何背景保留在场景中并停用，旧美术资源保留。

实际游戏预览见 `TestCode/FishingCartoonPreview.png`。已检查实际捕获/重生、换饵、钓手、结算、升级按钮与存档恢复，以及捕获飘字、鱼钩弹动和能量条过渡。

### 水面流动 Shader

`TestCode/Art/Cartoon/CartoonBay.mat` 已使用 `Peter28/Fishing/Cartoon Water`。上下背景共享材质与原图 UV，在水面附近做微小纹理扰动，附加稀疏、缓慢移动的青白亮纹；通过区域遮罩保护天空、码头、渔夫和深水珊瑚。背景依赖整张原图的 UV，不应加入 Sprite Atlas。此效果沿用精灵渲染，不需要新增灯光、后处理或逐帧创建对象。

在该材质 Inspector 调整：

| 参数 | 当前值 | 用途 |
| --- | --- | --- |
| Wave Amplitude | 0.002 | 水线起伏与近水面扰动幅度 |
| Flow Speed | 0.65 | 流动速度；设为 0 停止运动 |
| Highlight Strength | 0.12 | 浅色波纹强度 |
| Highlight Color | 浅青白 | 波纹颜色 |

波幅和亮纹强度都设为 0 可恢复静态原图。`FishingCartoonArt` 重建时会保留材质中的自定义参数。

已在当前 URP 的 Play 模式验证 Shader 支持、两层背景共享材质、时间与帧数推进，并对比相隔约 1.2 秒的画面：水面区域有变化，天空、码头、深水区域未变化，Shader 编译消息和当次 Console 错误均为 0。预览见 `TestCode/FishingWaterPreview.png`。本次只验证水面视觉，不重复运行玩法测试或制作独立构建。

实现核对了 Unity 技能 `craft-game-floors/references/vfx.md`、`visual-scorecard.md`，以及 [Unity 6000.6 Shader 时间变量](https://docs.unity3d.com/6000.6/Documentation/Manual/SL-UnityShaderVariables.html) 与 [URP Unlit Shader 结构](https://docs.unity3d.com/6000.6/Documentation/Manual/urp/writing-shaders-urp-basic-unlit-structure.html)。沿用现有精灵路径，未引入 3D 光照或 Toon Shader。范围内视觉评估：配色一致性 4/5、风格一致性 4/5、效果可读性 3/5 → 4/5；收尾降低了波幅与亮纹强度。

## 交互 VFX · 2026-12-02

- **接触鱼**：鱼进入诱鱼范围并成为当前目标时，出现青色气泡与小圆波；同一目标不逐帧重复，切换目标另有 0.3 秒冷却。
- **开始咬钩**：咬钩进度越过 25% 时，短暂出现暖金闪光与气泡；成功钓起时使用更强的星芒、水波，并沿用鱼钩弹动和收益飘字。
- **换鱼饵**：成功换饵后在鱼钩处产生青金双层扩散波与上浮气泡。手动/自动换饵共用此效果；能量已满或备用饵不足时不播放成功特效。
- **抛竿入水**：鱼钩实际穿过水面时产生小水花和扁平水波。
- 自动钓手采用较少的粒子。特效保持约 0.35–0.72 秒，通过渐隐和缩小退出；绘制在鱼群之上、HUD 之下。

场景中 `FishingWorldView` 所在对象已安装 `FishingVfx`。其 **Intensity** 为统一强度（默认 0.85，设为 0 关闭新特效），**Water Color / Bite Color** 分别控制青色水纹和金色反馈。`FishingVfxBuilder.Install(game)` 可在编辑模式重新安装，重建演示时也会调用并保留组件调参。

特效复用 **2 个 ParticleSystem 与 12 个水波 LineRenderer**，每个粒子系统上限为 128。气泡和星芒由 `TestCode/Art/Cartoon/FishingVfx.shader` 绘制，材质为 `BubbleVfx.mat` / `SparkVfx.mat`，无需额外贴图或新包。随机变化使用独立随机源，不占用鱼群使用的 Unity 随机序列。

已在 Play 模式验证实际入水、接触去重、25% 咬钩、捕获、手动/自动/无效换饵；连续 20 次效果后对象数量不变，粒子与水波按时消失，存档保持原样。另通过 `VerifyFishingSystem.RunPlayIntegration()` 的捕获/重生、钓手、结算、升级与存档回归。Shader 编译与当次 Console 均无错误。实际预览为 `TestCode/FishingVfxPreview.png` 和 `FishingBaitVfxPreview.png`，未制作独立构建。

验证参考 Unity 技能 `craft-game-floors/references/vfx.md`、`visual-scorecard.md` 及 [ParticleSystem.EmitParams](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/ParticleSystem.EmitParams.html)、[ParticleSystemRenderer](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/ParticleSystemRenderer.html)。本轮仅评估 2D 特效：配色一致性 4/5、风格一致性 4/5、反馈可读性 3/5 → 4/5；收尾放大咬钩/捕获的星芒并提高扩散速度。

## 鱼群增量试玩版 · 2026-12-02

这一轮把成长分成「更多鱼 → 更快捕获 → 更快补充」：鱼群容量永久增加，减少寻找目标的空档；钓鱼速度、范围、节能与自动钓手负责把密度转化成渔获。鱼数增长不等于金币收益同比增长，实际收益仍受能量、鱼种和操作影响。

基础鱼群从固定 34 尾调整为 **18 尾**。成长图新增以下四个节点，原有 17 个节点及其布局、条件保留，总计 **21 个节点**。

| 节点 | 首级价格 / 等级上限 | 每级效果 | 解锁条件 |
| --- | --- | --- | --- |
| 撒饵聚鱼 | 30 金币 / 3 级 | 鱼群容量 +6 尾 | 初学钓手 |
| 鱼群迁入 | 120 金币 / 3 级 | 鱼群容量 +10 尾 | 撒饵聚鱼 3 级、第 2 章 |
| 丰饶海湾 | 380 金币 / 2 级 | 鱼群容量 +15 尾 | 鱼群迁入 3 级、第 3 章 |
| 活水循环 | 90 金币 / 3 级 | 补充速度 +25% | 撒饵聚鱼 2 级 |

价格随等级按 1.65 倍递增。依次买满三层鱼群节点，容量为 **18 → 36 → 66 → 96 尾**；第一笔 30 金币即可看到 18 → 24 尾。活水循环满级时补充速度为 ×1.75，原有 3–6 秒重生缩短为约 1.71–3.43 秒。

- 钓鱼 HUD 显示「当前可钓数量 / 容量」、补充倍率和本轮金币/分钟；结算页保留本轮速率。该速率使用实际渔获价值除以水下经过时间，包含换饵等待，不含抛竿动画、码头和成长图时间，不代表自动或离线收益。
- 成长图详情显示容量和补充速度的本级购买前后数值；购买后立即更新鱼群，下一轮满额补齐。
- 鱼对象按需创建并复用，重复抛竿不会持续增加对象。策划降低数量时停用超出容量的鱼，避免它们继续游动或参与选鱼。
- `FishingBalance.asset` 的 `FishPopulation` 是基础数量，`MaximumFishPopulation` 为配置容量上限，当前 120，允许 1–240。新节点效果键为 `population`（增加尾数，建议整数）与 `restock`（增加补充速度，0.25 表示 +25%）；同样支持拖动、追加后继和编辑前置/章节条件。
- 沿用现有存档键和稳定节点 ID，不清空金币与旧升级。现有树通过显式追加迁移，日后重建不会自动恢复策划主动删除的分支。

已通过 `VerifyFishingPopulation.Run()` 的数量、价格、章节、满级、配置上限、补充倍率、收益速率和存档检查；Play 模式验证实际 18/24/36/66/96 尾、真实节点购买保存、补充计时、反复出竿与降低容量。原钓鱼循环集成检查通过，验证后恢复玩家存档。截图见 `TestCode/FishingPopulationBase.png`、`FishingPopulationBay.png` 和 `FishingPopulationTree.png`。验证参考 Unity 技能 `craft-game-floors/references/playable-loop.md`；尚未做长时间收益平衡或独立构建，当前数字用于下一轮试玩反馈。

## 基础内容

- 固定正交侧视镜头，水面位置为视口高度 0.8，上方 20% 岸上、下方 80% 水下。
- 六种鱼按深度分布，价值依次为 8、12、18、25、36、50 金币；深水鱼咬钩较慢、耗饵更多。
- 四条升级路线：每级咬钩耗能乘 0.88；每级钓鱼速度增加 0.22 倍；最多 3 位自动钓手；每级诱鱼半径增加 0.3。
- 自动钓手以玩家基础速度的 65% 钓鱼，使用诱鱼半径的 80%，咬钩与玩家共享能量，统计独立贡献；同一条鱼不会同时分配给多个鱼钩。
- 单轮结算、重复出竿、鱼群重生、抛竿动画、咬钩进度、收益飘字、水草与气泡动画、合成提示音。
- 工坊为从中心发散的 21 节点成长图，支持多级前置、章节条件和交叉路线。金币不足、条件未满足或满级时禁止购买。
- 能量容量和备用鱼饵可通过额外分支提升；上述 100 能量与 2 份备用饵为初始值。

## 策划编辑升级树

退出 Play Mode 后，双击 `TestCode/Data/FishingUpgradeTree.asset`，或打开 `Tools > Peter28 > Fishing > 安装或打开节点升级树`。拖动布局，右侧修改内容，点击「+ 后继」追加节点，点击「连接 →」关联现有节点，支持自动保存与撤销/重做。

详细操作、条件组合和效果键见 [升级树说明](../../../System/UpgradeTreeSystem/README.md)。游戏直接读取这份资源，无须重新生成场景。重建钓鱼演示也会保留已有树配置。

当前用 **完成 3 轮到第 2 章、完成 8 轮到第 3 章** 演示章节解锁，并未编写完整剧情。`FishingBalance.asset` 的 `AdvanceDemoChapters` 可以关闭自动推进。正式剧情通过 `FishingGame.ReachStoryChapter(int)` 和 `CompleteStoryFlag(string)` 设置进度并保存。

## 数据与扩展

| 位置 | 用途 |
| --- | --- |
| `Runtime/FishingSession.cs` | 与视图分离的资源、结算和升级规则 |
| `Runtime/FishingGame.cs` | 输入、鱼群分配、自动钓手与玩法连接 |
| `Runtime/FishingTown.cs` / `FishingTownHud.cs` | 小镇移动、地点交互、镜头往返与售鱼提示 |
| `Runtime/FishingFishView.cs` | 鱼的移动、咬钩表现和重生 |
| `TestCode/Data/FishingBalance.asset` | 能量、备用饵、鱼群数量、基础范围 |
| `TestCode/Data/FishingUpgradeTree.asset` | 21 个可编辑节点、位置、条件、价格和效果 |
| `TestCode/Data/Fish0.asset` 至 `Fish5.asset` | 六种鱼的价值、耗能、速度、深度和外观 |
| `TestCode/Fish.prefab` | 鱼的视图预制体 |
| `TestCode/Art/` | 本原型的 2D 美术与独立中文 TMP 字库 |

第一版专注一个海湾内的完整增长循环，没有离线收益、区域解锁、任务或背包容量。当前为卡通 2D 插画与精灵资源，后续可继续细化。

替换为 **3D 模型、2D 显示** 时，保留 `FishingSession`、XY 平面移动规则和正交相机，将 `FishingFishView` 的 `Body` 显示部分改为模型子物体及朝向控制；岸上与水下物件也可以逐步换成模型。现阶段 Body 仍使用 SpriteRenderer，尚未实现 3D 模型适配器。

存档使用本机 PlayerPrefs 键 `Peter28.FishingSystem.Progress.v1`，不影响其他系统。需要重新体验首轮时，仅删除此键即可。

旧版四项升级保留为基础加成，新的节点购买在其上叠加，旧等级不会自动映射为已购买节点。新存档按稳定节点 ID 记录等级；移动、改名与节点排序不会影响进度。

## 验证与维护

- `Tools > Peter28 > Fishing > Verify rules`：检查资源消耗、换饵边界、自动结束、结算幂等、升级价格/上限和存档序列化。
- `Tools > Peter28 > Fishing > 验证节点升级效果`：检查六类效果实际生效、购买阶段限制、计数/章节门槛、旧存档和重新加载。
- `Tools > Peter28 > Fishing > 验证鱼群成长`：检查鱼群数量、补充速度、价格、前置与章节、上限、收益速率和存档兼容；使用临时配置副本，不改玩家存档。
- 在新打开的演示 Play Mode 中使用 `Tools > Peter28 > Fishing > 验证小镇往返（Play）`：检查移动、工坊、升级保存、码头、手动/耗尽回镇、重复循环和输入隔离。测试后退出 Play，恢复干净场景；原存档会恢复。
- 在新打开的演示 Play Mode 中运行 `VerifyFishingSystem.RunPlayIntegration()`：检查实际场景引用、按钮连接、鱼的捕获/重生、钓手捕获、金币和装备保存。验证会恢复原有存档；运行后退出 Play Mode 即可恢复干净场景。
- 在新打开的演示 Play Mode 中运行 `VerifyFishingInput.Run()`：注入临时 Input System 设备，验证鼠标移动、按住左键捕获、Space 抛竿/换饵和 R 收竿；结束后移除测试设备并恢复存档。需要 Game 视图获得焦点。
- `Tools > Peter28 > Fishing > Create or rebuild demo`：重新生成本系统演示场景和美术。要求先保存当前场景并退出 Play Mode；重建会覆盖演示场景布局，已有鱼种和玩法数值保留。

设计参考：[Shelldiver 官方 Steam 页面](https://store.steampowered.com/app/3862670/Shelldiver/)。此原型借鉴短轮次采集、出售与升级循环，操作对象改为鱼钩。
