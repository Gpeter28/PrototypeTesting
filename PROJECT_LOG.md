# PrototypeTesting 原型总览与操作记录

[仓库入口](AGENTS.md) · [项目架构](ARCHITECTURE.md) · [文档索引](docs/index.md)

截至 2026-12-09，项目包含 **6 个游戏玩法原型、18 个系统与技术实验**。共用系统按模块计一次，例如钓鱼和星际打捞都使用同一套升级树。下方入口按当前工作区核对，包含尚未提交的内容。

项目使用 Unity **6000.6.0f1**。试玩时可在 Unity 的 Project 窗口打开对应场景，再点击 Play。当前项目构建场景列表依次启用了 `FissionDemo`、`SampleScene` 和 `OrbitRogue`，其余演示可从各自入口打开。[编辑器版本](ProjectSettings/ProjectVersion.txt) · [构建场景列表](ProjectSettings/EditorBuildSettings.asset)

## 游戏玩法原型

| 原型 | 一局怎么玩 | 入口与当前进展 |
| --- | --- | --- |
| **石誓城 · 城门守卫**（SwarmDemo） | 在手绘中世纪石城前控制红羽骑士，Shift 冲刺，平时自动射击，也可按住右键瞄准。拾取经验后从最多三张升级卡中选择。散射、穿透、分裂和命中追击可以组合。开局可见两列四排、共 8 座营帐，1 座步兵营已驻军，其余 7 座可通过支援卡启用。另有箭塔、炮塔与闪电塔。目标是守卫存活 180 秒。 | [FissionDemo 场景](Assets/Scenes/FissionDemo.unity)，按 Enter 出城。首次出城通过共用教程系统练习走位、冲刺、指定射向和拾取经验；每步仅开放对应输入，战斗中可按 H 跳过或重看。点城门或按 T 可暂停战场并进城。城门旗火、市集棚布和炉烟均有动效，防御塔和营帐会随开火或出兵作出动作。骑士、守军和敌兵已有逐帧步态与出手动作，弩矢命中、挥砍和落锤各有独立反馈。将军落锤在技能资产的第 6 帧执行 2D 范围判伤。四波攻势逐步引入追击骑士的金甲疾兵、范围震击和两翼夹攻，波间回收场上经验。开局、暂停、选卡、城镇和结算界面统一切换，静音与潮汐钓场共用。城内骑士营地仍是养成占位，城门没有独立耐久。[原型说明](Assets/SwarmDemo/README.md) · [攻势脚本](Assets/Scripts/Games/Prototype/SwarmDemo/Scripts/World/CitadelAssault.cs) · [弹体机制](Assets/SwarmDemo/ProjectileArchitecture.md) |
| **潮汐钓场**（FishingDemo） | 从可步行的 2D 小镇出发：左侧工坊用金币升级 21 节点成长图，右侧码头进入钓鱼。操纵鱼钩诱鱼、换饵或收竿，售出渔获后回镇。鱼群从 18 尾逐步增至 96 尾，并可提高补充速度、捕获效率、范围、备用饵或雇用自动钓手。 | [FishingDemo 场景](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingDemo.unity)，Play 后进入小镇，首次游玩有可重看的分步钓鱼教程。A/D 或方向键移动，点击地面行走，靠近建筑按 E；U 自动前往工坊，Space 自动前往码头。水下仍有持续诱鱼（F）、自动换饵（B）、实时鱼群与金币/分钟。工坊通过界面栈覆盖小镇，关闭后回到原处；自动换饵独立保存。沿用卡通画风、水面 Shader 和交互 VFX。[玩法与数值说明](Assets/Scripts/Games/Prototype/FishingDemo/README.md) · [小镇实机画面](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingTownPreview.png) |
| **Orbit Rogue** | 在 3D 遗迹中控制像素角色，旋转镜头、连续近战、冲刺躲开地面预警。三波敌人数为 5、7、9，波间选择伤害、速度或生命强化，末波有强化敌人。 | [OrbitRogue 场景](Assets/System/OrbitRogue/TestCode/OrbitRogue.unity)。右键拖动视角，左键攻击，空格冲刺。左键近战在技能资产的第 3 帧执行 3D 范围判伤。当前是固定场地的单局战斗，角色使用朝向镜头的像素图。[玩法说明](Assets/System/OrbitRogue/README.md) |
| **VECTOR 竞技场**（FPSSystem） | 第一人称三波挑战。用冲刺、滑铲、滑铲跳和空中转向穿过坡道与掩体，用可瞄准、换弹和爆头的步枪攻击哨兵。敌人沿导航网格追击，预警后发射可躲避的弹丸。 | [VectorArena 场景](Assets/System/FPSSystem/TestCode/VectorArena.unity)，按 Enter 开始。工作区另有 Windows 构建 `Builds/VectorFPS/VectorFPS.exe`。[操作与移动机制](Assets/System/FPSSystem/TestCode/README.md) |
| **Salvage Protocol · 星际打捞**（SpaceIncremental） | 从船坞出航，移动战机自动攻击三类敌机，打捞残骸填充货舱。主动返航或燃料耗尽后出售，船体耗尽只保留一半价值。收入用于七条永久改装路线，包括解锁僚机。 | [SpaceIncremental 场景](Assets/System/SpaceIncremental/TestCode/SpaceIncremental.unity)，按空格出航，R 返航。HUD 随界面启停绑定会话事件。独立 ECS World 集中模拟敌群，批量绘制，JSON 保存永久进度。工作区另有 Windows 构建 `Builds/SpaceIncremental/SalvageProtocol.exe`。[玩法说明](Assets/System/SpaceIncremental/README.md) · [历史验证记录](Assets/System/SpaceIncremental/TestCode/Verification.md) |
| **沉没地窟**（DungeonPrototype） | 斜俯视 2.5D 单人 PvE。走实体走廊进入随机分岔房间，清敌后选强化，击败首领通关。HUD 显示生命与四个技能冷却，冰霜减速、护盾和红圈预警可在战斗中验证。 | [SunkenVault 场景](Assets/System/DungeonPrototype/TestCode/SunkenVault.unity) · [操作与配置](Assets/System/DungeonPrototype/README.md) |

## 系统与技术实验

### 场景工具与技术演示

| 系统 | 验证的内容 | 场景或入口 |
| --- | --- | --- |
| **3D 建造沙盒**（BuildingSystem） | 用轮盘选择地板、墙体、坡道和立柱，在多层网格上预览、旋转、建造或拆除。包含墙边吸附、支撑检查、撤销与重做、本地 JSON 地图存取。 | [BuildingSandbox 场景](Assets/System/BuildingSystem/TestCode/BuildingSandbox.unity) · [操作说明](Assets/System/BuildingSystem/README.md) |
| **2.5D 战争迷雾**（FogOfWarSystem） | 用相同障碍布局对比平面视线和考虑地形高度的遮挡。保留已探索区域，多视野源合并揭雾，小地图展示逻辑可见性。可在高台切换高度规则直接观察差异。 | [平面场景](Assets/System/FogOfWarSystem/TestCode/FogFlatDemo.unity) · [高度场景](Assets/System/FogOfWarSystem/TestCode/FogHeightDemo.unity) · [代码图解](Assets/System/FogOfWarSystem/TestCode/CodeWalkthrough.md) |
| **ECS 移动方块**（ECSExample） | 两组各 64 个方块实体。改变速度、增删 FastTag 或成批增加实体，观察同一实体的 ID、组件组合（Archetype）和内存块（Chunk）占用如何变化。 | [EcsExample 场景](Assets/System/ECSExample/TestCode/EcsExample.unity) · [教学说明](Assets/System/ECSExample/README.md) |
| **格子背包存储对比**（InventoryStorageSystem） | 比较位图、二维布尔数组和二维物品 ID 数组在放置、移除、首空位搜索及占用查询中的表现。位图占用载荷更小，查询耗时随布局与操作而变。 | 编辑器菜单 `Tools > Peter28 > Inventory Storage` 下的 `Verify Correctness` 与 `Run Benchmark`。[运行说明](Assets/System/InventoryStorageSystem/README.md) · [历史测量与适用范围](Assets/System/InventoryStorageSystem/TestCode/Results/Results.md) |
| **音频管理**（AudioSystem） | 以事件发起播放，共享异步加载并复用 AudioSource。提供五类通道、独立音量与暂停、音乐交叉淡化和按优先级打断语音。当前后端为 Unity 原生音频。 | [AudioSystemDemo 场景](Assets/System/AudioSystem/TestCode/AudioSystemDemo.unity)，配合 `Tools > Audio System > Debugger and Demo` 操作。[接口说明](Assets/System/AudioSystem/README.md) · [已有验证报告](Assets/System/AudioSystem/TestCode/Results/Verification.txt) |

### 战斗、成长、叙事与界面模块

| 系统 | 验证的内容 | 场景或入口 |
| --- | --- | --- |
| **Buff 系统** | 按来源施加、叠加、刷新和驱散限时效果。演示用中毒、加攻和附带周期范围伤害的火焰展示单效果与组合效果。 | [BuffSystemDemo 场景](Assets/Scenes/BuffSystemDemo.unity) · [配置说明](Assets/Scripts/System/BuffSystem/README.md) |
| **事件系统**（EventSystem） | 伤害、治疗与 HUD 订阅演示。主版用强类型事件和可选 owner 管理订阅，另保留字符串 ID 直接传参版（departed）及精简委托版（Old）。 | [主版场景](Assets/Scenes/EventSystemDemo.unity) · [直接传参版场景](Assets/Scenes/EventSystemDemoDeparted.unity) · [三版接口和 Old 验证入口](Assets/Scripts/System/EventSystem/README.md) |
| **本地设置保存**（SettingsSystem） | 按作用域保存布尔、整数、浮点和文本。两个原型共用静音，自动换饵从旧进度迁移并独立保存。 | [接入与设置键](Assets/System/SettingsSystem/README.md) · [迁移验证](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Editor/VerifyFishingSettings.cs) |
| **UI 布局管理**（UILayoutSystem） | 参考 m96 的 WindowD，支持普通、叠加、遮盖及清栈窗口。uGUI 与 UI Toolkit 可以共用返回栈。 | [布局接入与示例](Assets/System/UILayoutSystem/README.md) · [导航回归](Assets/System/UILayoutSystem/TestCode/Editor/UILayoutChecks.cs) |
| **技能编辑与判伤**（SkillSystem） | 编辑帧率、动画、多个命中帧及各击伤害、范围、局部偏移。可逐帧预览精灵或 3D 模型，同一资产支持 2D 圆形和 3D 球形判定。 | Unity 菜单 `Tools > Peter28 > Skills > Skill Editor`，或双击[双段攻击示例](Assets/System/SkillSystem/TestCode/Skills/TwinStrike.asset)。[编辑与战斗接入](Assets/System/SkillSystem/README.md) |
| **区域引导教程**（TutorialSystem） | 按步骤开放当前操作和屏幕目标，遮挡非目标区域的点击；手动读取鼠标、键盘和手柄的玩法共用同一份许可。各原型分别记录是否完成或跳过，可手动重看。 | [系统与接入说明](Assets/System/TutorialSystem/README.md) · [回归检查](Assets/System/TutorialSystem/TestCode/Editor/TutorialGuideChecks.cs) |
| **放射状升级树**（UpgradeTreeSystem） | 编辑器与游戏共用节点配置，支持前置等级、剧情与计数条件、递增价格、效果和图形布局。钓鱼成长图和星际打捞改装树是两份实际配置。 | [钓鱼升级树](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Data/FishingUpgradeTree.asset) · [太空改装树](Assets/System/SpaceIncremental/TestCode/Data/SpaceUpgradeTree.asset) · [编辑说明](Assets/Scripts/System/UpgradeTreeSystem/README.md) |
| **分层天赋树**（TalentTreeSystem） | 示例有 15 层、45 项天赋。按角色等级发放点数，用累计投入解锁后续层。普通天赋可多级，大技能同行互斥，退点时检查依赖。支持配置导入导出和玩家加点存取。 | [TalentTreeSystem 场景](Assets/Scripts/System/TalentTreeSystem/TestCode/TalentTreeSystem.unity) · [示例配置](Assets/Scripts/System/TalentTreeSystem/TestCode/Data/TalentTree.json) |
| **JSON 存储**（JsonStorageSystem） | 为纯数据提供 UTF-8 JSON 读写、失败结果和持久化路径。写入先生成临时文件再替换目标。天赋树用于保存配置与进度，星际打捞在此基础上处理版本和备份恢复。 | [JsonStorage 源码](Assets/Scripts/System/JsonStorageSystem/Runtime/JsonStorage.cs) · [天赋树存储接入](Assets/Scripts/System/TalentTreeSystem/Runtime/TalentTreeStorage.cs) |
| **摄像机控制**（CameraSystem） | 镜头位姿和镜头参数可独立过渡、取消，也可保存和恢复快照。对话演示用它做镜头移动、旋转与视野变化。 | [CameraDirector](Assets/Scripts/System/CameraSystem/Runtime/CameraDirector.cs) · [独立验证脚本](Assets/Scripts/System/CameraSystem/TestCode/Editor/VerifyCameraSystem.cs) |
| **分支对话**（DialogueSystem） | 可测试直接对话和带演出的对话。字幕与可滚动选项驱动节点分支，演出会锁定玩家输入，调度走位、镜头和动画，支持中断与恢复控制。 | [DialogueDemo 场景](Assets/Scripts/System/DialogueSystem/TestCode/DialogueDemo.unity) · [资源与接口](Assets/Scripts/System/DialogueSystem/README.md) |
| **演出流程表与时间轴**（CinematicSystem） | 按秒编辑角色和镜头位姿关键帧，可在场景摆位、录制、分段预览和播放。可按技能命中帧精确定位角色与镜头。编辑器与运行时均有操作界面，运行时使用独立副本。 | [CinematicDemo 场景](Assets/Scripts/System/CinematicSystem/TestCode/CinematicDemo.unity) · [编辑器与运行时说明](Assets/Scripts/System/CinematicSystem/README.md) |
| **循环滚动与对象池**（LoopScrollSystem） | 横向、纵向列表复用可视格子，展示回收与重新绑定、跳转、有限或无限索引，以及创建数与池占用。基于项目内 LoopScrollRect 1.1.5。 | [UIScene 场景](Assets/Scenes/UIScene.unity) · [演示说明](Assets/Scripts/System/LoopScrollSystem/README.md) |

[SampleScene](Assets/Scenes/SampleScene.unity) 另含基础相机、灯光、Canvas 和普通滚动视图，可作 UI 布局对照。项目自有场景共 18 个，随第三方 LoopScrollRect 附带的 4 个示例单独存放在 [Samples~](Assets/Scripts/Outer/LoopScrollRect-1.1.5/Samples~)。

## 操作记录

每项任务结束前按日期在本节末尾追加一条，写清涉及的原型或路径、实际操作、验证结果和遗留事项。同一天的多项任务可分别记录。功能或入口变化时，同步修改上方对应条目。

### 2026-12-02 · 建立原型总览与统一操作记录

- **盘点**　核对玩法目录、两处系统目录、场景、构建设置和已有测试资料，按当前工作区整理上述 19 项内容。将进行中的守城攻势、钓鱼手感调整及音频系统计入现状。
- **改动**　在项目根目录新增本文件，并在 [AGENTS.md](AGENTS.md) 中写入后续任务查阅、追加日志和同步原型总览的约定。
- **验证范围**　已核对两份文档中的本地链接，覆盖 19 个模块和全部 18 个项目自有场景。此次未启动 Unity、重跑玩法测试或重新构建。表内历史报告保留各自的运行条件。

### 2026-12-02 · 石誓城的操作、教学与四波守城战

- 在 [守城原型](Assets/SwarmDemo/README.md) 中加入定向冲刺、鼠标和手柄瞄准，以及跟随实际输入推进的四步中文教学。教学可以收起或重看，HUD 显示冲刺冷却、波次和敌情。
- 将 180 秒战斗分成四波。前三波结束时回收地面经验。中后段加入直奔骑士的侧翼疾兵、重甲震击与双翼夹攻，金色路线和橙色范围提示可躲避的攻击。
- 已在 Unity 6000.6 Play 模式验证输入、四步教学、城镇暂停与返回、手柄选卡、预警与命中、经验回收、四波胜利及失败重开。同一随机种子的加速自动试玩中，原地站守约 139 秒后倒下，走位并在近敌时冲刺的对照局以 86 点生命完成 180 秒。难度手感仍需真人试玩评估。
- 修复战斗中重编脚本后旧 HUD 读取失效武器状态的问题。实测域重载后回到准备界面，武器与第一波均重新就绪。另已验证城门点击、进出城冻结，以及 16:10 和竖屏下 HUD 与战场对齐。

### 2026-12-02 · 潮汐钓场卡通水面流动

- 在 [FishingDemo 卡通美术目录](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Art/Cartoon/) 新增 `FishingCartoonWater.shader`，将 `CartoonBay.mat` 接到水线扰动与稀疏漂移亮纹。两层背景共用材质，保护天空、码头、渔夫和深水背景；波幅、速度、亮纹强度及颜色可在材质 Inspector 调整。
- 更新 `FishingCartoonArt` 重建接入，保留材质调参；补充模块说明与原型总览。未更改钓鱼数值或存档，未安装包；改动前备份位于 `Temp/FishingBeforeWaterShader.zip`。
- 当前 URP Play 模式验证通过：Shader 受支持且编译消息为空，背景共享材质，帧数和动画时间正常推进。冻结玩法后对比相隔约 1.2 秒的 1920×1080 帧，水面采样区有 28,018 个像素发生超过 2 色阶的变化，天空、码头、深水采样区均为 0。目视检查无拼接缝，收尾降低波幅和亮纹；当次 Console 错误为 0。
- [实际画面](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingWaterPreview.png) 与 [参数说明](Assets/Scripts/Games/Prototype/FishingDemo/README.md) 已保存。退出本次验证 Play，恢复 `runInBackground=false`，保留原钓鱼场景且无未保存场景修改。本次仅做视觉验证，未重复玩法全套测试或独立构建。

### 2026-12-02 · 潮汐钓场交互 VFX

- 新增 [FishingVfx](Assets/Scripts/Games/Prototype/FishingDemo/Runtime/FishingVfx.cs) 与卡通气泡/星芒 Shader，接入目标接触、25% 咬钩、成功捕获、手动/自动换饵和实际穿越水面的入水水花。加入接触冷却与较轻的自动钓手效果；在场景组件中可调整统一强度和配色。
- 新增 `FishingVfxBuilder`，安装两份独立材质并保存钓鱼场景引用，重建入口也包含安装步骤。每场景预建 2 个粒子系统和 12 个水波渲染器，每次触发复用；未修改鱼种数值、升级或存档格式，未安装包。改动前备份位于 `Temp/FishingBeforeVfx.zip`。
- Play 验证通过：入水、接触去重、咬钩与捕获事件、手动/自动换饵及满能量不触发效果；20 次连续效果后对象数量不增长，粒子及水波到期退出，存档未改变。首次验证将其他鱼钩的活动状态计入对象池统计而失败，修正为包含停用对象的统计后通过。
- 原有 `VerifyFishingSystem.RunPlayIntegration()` 通过，覆盖捕获重生、钓手、结算、升级购买和存档恢复。Shader 编译与当次 Console 无错误；检查实际画面后放大星芒并增加扩散速度。[咬钩预览](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingVfxPreview.png) · [换饵预览](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingBaitVfxPreview.png)。
- 验证结束后退出本次 Play，恢复 `runInBackground=false`，钓鱼场景保持已保存。未制作独立构建；强度仍可通过试玩反馈继续调节。

### 2026-12-02 · 石誓城中世纪美术

- 将 [城外关隘与城内市集](Assets/SwarmDemo/Art/Stonewatch/) 接入守城场景。左侧灰石城门、城外车辙和右侧开阔地对应原有战场范围。点击城门可移入石板广场。
- 为守卫、友军、三类敌兵及支援建筑接入 [20 张纹章战棋素材](Assets/SwarmDemo/Art/Heraldry/)。准备界面和城防面板改用城堡卷首画、羊皮纸、铜饰和酒红色盾徽，15 张强化卡改用对应武器或建筑图标。
- 在独立的 Unity 6000.6.0f1 编辑器实例中通过编译并运行 [FissionDemo](Assets/Scenes/FissionDemo.unity)。实测战斗驻军面板、金色冲锋与橙色震击预警、点击城门进城冻结、返回战场，以及拾取经验后出现三张强化选项。修正了嵌套预制体沿用旧文字颜色的问题，卡名、说明和等级现用深色油墨。已在实机复核三种营地长名称均能完整显示。已核对新增的 33 张图片均有有效引用，15 项强化配置与基线相比仅替换图标。[战斗实机截图](Assets/Scripts/Games/Prototype/SwarmDemo/TestCode/StonewatchMedievalPreview.jpg)。本次验证覆盖编辑器 Play 模式，未另做独立构建。

### 2026-12-02 · 潮汐钓场鱼群增量

- 将基础鱼群由固定 34 尾改为 18 尾，在 [成长图](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Data/FishingUpgradeTree.asset) 追加撒饵聚鱼、鱼群迁入、丰饶海湾和活水循环。容量依次成长为 18 → 36 → 66 → 96，首级 30 金币增加 6 尾；补充速度最高 ×1.75。逐项对比备份，原有 17 个节点配置完全保留，目前共 21 个，仍支持策划拖动、追加及前置/章节条件编辑。
- 修改 `FishingSession`、`FishingGame`、`FishingFishView`：数量与补充效果实际接入生成、重生和选鱼；鱼对象按需创建，反复出竿复用，调低容量时停用多余对象。配置上限当前 120、硬上限 240。HUD、结算页和成长图显示鱼群规模、补充倍率与实际本轮金币/分钟。同步更新钓鱼说明和共用升级树效果说明，未更改存档格式。
- 新增 [鱼群规则验证](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Editor/VerifyFishingPopulation.cs)，数量阶梯、价格、前置与章节、满级、配置上限、补充速度、速率计算和旧存档检查通过；节点升级和原钓鱼规则检查也通过。Play 实测 18/24/36/66/96 尾、真实 UITK 购买并保存等级、捕获扣减可用数量、实际重生时间除以 1.75、连续三次出竿对象不增长，以及容量调低后多余鱼停用。原 `RunPlayIntegration()` 的捕获/重生、换饵、钓手、结算、成长图按钮和存档检查通过。
- 已查看 [初始鱼群](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingPopulationBase.png)、[成长后鱼群](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingPopulationBay.png) 和 [成长图](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingPopulationTree.png) 的实际画面，确认新增 HUD 内容和节点没有裁切。初期曾被并行修改中的 SwarmDemo 编译错误阻塞，等待其修复后继续，未代改该原型。
- 改动前备份为 `Temp/FishingBeforePopulation.zip`。验证后恢复原玩家存档（172 金币），退出本次 Play，恢复 `runInBackground=false`，钓鱼场景无未保存修改；当次 Console 无错误。未做独立构建或长时间经济平衡，鱼群密度、升级价格与收益节奏仍待真人试玩反馈。

### 2026-12-02 · 石誓城移动、攻击动画与打击特效

- 在 [角色美术](Assets/SwarmDemo/Art/Heraldry/Resources/) 中加入骑士、步兵、弓手、将军和三类敌兵的逐帧姿势。步伐随位移推进，真实出手驱动弩身后坐、弓弦松开、挥剑、扬斧、突进或落锤。[战斗动作实机动图](Assets/Scripts/Games/Prototype/SwarmDemo/TestCode/StonewatchCombatMotion.gif) 为安排双方单位后从游戏画面截取的近景。
- [战斗反馈](Assets/Scripts/Games/Prototype/SwarmDemo/Scripts/Presentation/CitadelCombatFeedback.cs) 复用 128 个精灵渲染器表现箭矢命中火星、近战斩痕、扬尘、炮击与重锤碎石、击败时的破盾。随机变化独立于战斗随机数。
- Unity 6000.6.0f1 独立 Play 实测通过：骑士与三类守军的步态、弩身后坐、拉弓、挥剑和实际命中；三类敌兵的转向、受击、蓄力与释放，伤害分别为 10、14、18。暂停和进城会冻结表现，返回后特效正常消退；连续触发 190 次后仍复用同一批渲染器，重开后清空。
- 已将[弹体回归脚本](AgentScripts/VerifyProjectileArchitecture.cs)更新为原型当前使用的命名空间，实测通过，覆盖穿透、射程截断、阵营过滤、分裂继承与弹池回收等。验证范围为编辑器 Play 模式，未制作独立构建。

### 2026-12-02 · 石誓城的城池与建筑动效

- 为 [城门与内城地图](Assets/SwarmDemo/Prefabs/CitadelWorld.prefab) 绑定独立环境时钟。四面垛口旗、门楣吊旗、内城挂旗和市集棚布局部随风摆动；两座火盆、铁匠炉及两处烟囱的火光、火星与烟雾使用 27 个可复用的精灵渲染器。[地图着色器](Assets/SwarmDemo/Art/Stonewatch/Resources/StonewatchCloth/PaintedCloth.shader) · [实机近景动图](Assets/Scripts/Games/Prototype/SwarmDemo/TestCode/StonewatchCityArchitecture.gif)
- 弩塔回弹、炮管后坐、符文晶石放电及三种营帐的派兵动作，均由[建筑表现脚本](Assets/Scripts/Games/Prototype/SwarmDemo/Scripts/Presentation/CitadelBuildingMotion.cs)连接实际出手与生成事件。炮口、出兵点与射程沿用原有逻辑。
- Unity 6000.6.0f1 实测通过。点击城门能进城和返回；在城内烟火与棚布继续变化，城外计时与生命冻结。对比实机画面，旗、火和烟区域随时间变化，采样的石墙、广场石板和暂停后的城门区保持稳定。三塔实射、三营地出兵及满员不触发、动作复位与暂停冻结专项通过，着色器编译消息为零。本次验证覆盖编辑器 Play 模式，未制作独立构建。

### 2026-12-02 · 潮汐钓场可步行小镇

- 在现有 [FishingDemo](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingDemo.unity) 中接入横向 2D 海边小镇。新增 `FishingTown`、`FishingTownHud` 和安装工具 `FishingTownBuilder`；沿用现有原型目录与会话，在两台相机、HUD 之间切换，不增加独立场景。进入游戏先到镇里，工坊升级、码头出海、主动收竿或耗尽后结算回镇。
- 支持 A/D 与左右键、点击地面行走、地点按钮自动走到并互动、E 就近互动、U 前往工坊、Space 前往码头、Esc 取消行走。角色有四帧步态、转向、呼吸和脚下阴影；科技树打开时停止移动并屏蔽出海快捷键。镇内不消耗钓鱼能量，回镇售鱼提示显示真实收入并淡出。
- 使用内置 image_gen 生成 [小镇背景与渔夫](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Art/Town/README.md)，记录完整提示词；Unity 导入与切片并保存场景引用。首轮修正共享材质导致的角色串图及背景留边，改为贴图独立材质、按导入后实际宽度设置比例，加强底部提示对比。未安装新包，原 21 节点配置与价格、鱼种和存档格式保留。
- 新增 [小镇往返验证](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Editor/VerifyFishingTown.cs)，实测通过键鼠输入、移动边界、步态、工坊按钮、真实 UITK 购买及保存、输入隔离、码头出发、手动/耗尽返回、重复循环与对象数稳定。适配原钓鱼集成和输入验证的场景入口；`VerifyFishingSystem.RunPlayIntegration()`、`VerifyFishingInput.Run()` 均通过。早期检查发现旧测试仍点击隐藏的码头菜单，已改为当前可见的码头互动按钮；验证脚本的 MouseButton 类型歧义也已修正。
- 正常帧更新下再次完成点击工坊和码头往返，实际鱼钩捕获后回镇显示售鱼收入。保存 [小镇](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingTownPreview.png)、[工坊科技树](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingTownWorkshopPreview.png) 和 [回镇结算](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingTownReturnPreview.png) 画面；查看角色近景、常规镜头和繁忙界面后，六项 2D 画面评估均为 4/5，详情见原型说明。
- 开始时创建的 `Temp/FishingBeforeTown.zip` 被 Unity 启动时清理，原始临时备份现已不可用；另将完成版快照保存到 `Library/CodexBackups/FishingTown-20261202.zip` 供本机回看。验证使用本项目编辑器，不修改并行的守城原型；测试后恢复原玩家存档（172 金币），退出本次 Play，恢复 `runInBackground=false`，场景无未保存修改，当次 Console 错误为 0。当前工坊和码头可互动，民居与灯塔为装饰；NPC 任务、建筑经营和独立构建未包含在此次试玩增量中。

### 2026-12-02 · 定位石誓城试玩入口

- 核对场景与编辑器菜单，并在正在运行的 Unity Project 窗口选中 [FissionDemo.unity](Assets/Scenes/FissionDemo.unity)。已回读选中路径，定位完成。

### 2026-12-02 · 石誓城缩小城防与八营同屏

- 扩画[城外草地与石墙](Assets/SwarmDemo/Art/Stonewatch/EastGate.png)。用门洞两侧的火盆中心间距对比同分辨率原图，新门楼约为原先的 61%，旗火锚点、城门点击区、地面高亮和六个塔位随画面对齐。入城提示收为短牌，可行走区域向左延伸至营区。
- [营区](Assets/SwarmDemo/Prefabs/SupportDirector.prefab)按两列四排布置四座步兵营、三座弓兵营和一座将军营。塔和营帐缩为原尺寸的 60%，首局一营驻军、七营待命；支援卡在原址启用对应营帐，初始兵力和单营出兵周期沿用旧值。HUD 显示驻营数。[首局完整画面](Assets/Scripts/Games/Prototype/SwarmDemo/TestCode/StonewatchBarracksOverview.jpg)。
- Unity 6000.6.0f1 Play 模式实测：1920×1080 首次教程可见八座独立营帐，1336×835、1080×1920 下也未与 HUD 重叠；开局派出三名步兵，支援卡能逐步驻满八营。点击新门洞可入城冻结并返回。[支援回归](AgentScripts/VerifySupport.cs)通过，覆盖火炮范围伤害、闪电连锁、兵力补充及塔营上限。未制作独立构建。

### 2026-12-02 · 石誓城与潮汐钓场共用区域教程

- 新增[教程系统及接入说明](Assets/System/TutorialSystem/README.md)。每一步声明可用操作和可点击目标，支持 uGUI、UI Toolkit 和玩法直接读取的指针。不同原型各自保存完成或跳过状态，可随时重看。修复了遮罩刚显示时底层按钮仍可收到点击的问题，并将启用当帧的射线检查纳入回归。
- 石誓城的走位、冲刺、亮框瞄准和拾取经验四步均按真实战斗动作推进。训练中积满的升级经验会留到结束或跳过后选卡。[守城教程检查](Assets/Scripts/Games/Prototype/SwarmDemo/TestCode/Editor/VerifyStonewatchTutorialGate.cs)覆盖城门、征募、快捷键、从框外拖入、跳过和重看。原有自由游玩验收在出城后明确取消当局教程。
- 潮汐钓场新增码头出海、长按钓起练习鱼、收竿卖鱼三个步骤。教程期间暂停鱼饵消耗和自动钓手，回镇可重看。原有金币、升级与设置继续沿用。[钓鱼教程检查](Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Editor/VerifyFishingTutorialGate.cs)覆盖工坊、地面操作、快捷键、真实捕获和一次性结算。
- 原工程在 Unity 6000.6.0f1 编译通过。[共用规则检查](Assets/System/TutorialSystem/TestCode/Editor/TutorialGuideChecks.cs)通过。两个场景均在独立试玩副本的 2560×1440 与 1080×1920 窗口完成教程回归；另验 UI Toolkit 指针、提交事件及 1.5 倍面板缩放。自由游玩的小镇往返、钓鱼输入与工坊购买、守城支援和入城冻结均通过。试玩使用独立玩家偏好，原工程保持在已保存的 FissionDemo 场景。未制作独立构建。

### 2026-12-03 · 设置保存、事件回归与共用 UI 布局

- 新增 [SettingsSystem](Assets/System/SettingsSystem/README.md)。石誓城与潮汐钓场从同一设置读取静音，点击钓鱼声音按钮后切到守城，实际 AudioSource 保持静音。钓鱼首次读取旧存档时迁移自动换饵，回归覆盖显式关闭覆盖旧值、金币和出海次数保留。独立 Unity 编辑器进程重启后仍能读取两项修改。
- 核对 m96 客户端的 `WindowD.gs`、`UIConst.gs` 和 `WindowsConfig.gs`，新增 [UILayoutSystem](Assets/System/UILayoutSystem/README.md)。[守城 HUD](Assets/Scripts/Games/Prototype/SwarmDemo/Scripts/DemoHud.cs) 按游戏阶段切换开局、暂停、选卡、城镇和结算页。[钓鱼 HUD](Assets/Scripts/Games/Prototype/FishingDemo/Runtime/FishingHud.cs) 将小镇和钓场 Canvas、UI Toolkit 工坊纳入同一导航栈。关闭工坊可回到原地点，打开叠加页面保留常驻教程的层级。
- 审查[事件总线与调用方](Assets/Scripts/System/EventSystem/README.md)。修复两版演示中伤害回调立即治疗造成的 HUD 血量回退，以及[星际打捞 HUD](Assets/System/SpaceIncremental/Runtime/SpaceHud.cs) 禁用或重建后的订阅与按钮绑定。主版、直接传参版和 Old 分别通过 26、31、9 项检查，星际打捞综合验证通过 153 项，包括重新启用 HUD。
- Unity 6000.6.0f1 中完成原工程编译、两个场景的教程与自由操作回归、跨场景静音、窗口返回、旧档迁移和设置重启重读。两个原型各有一个活动的 Unity UI EventSystem，均使用 InputSystemUIInputModule。设置与游戏切换在独立试玩副本验证。未制作独立构建。

### 2026-12-03 · m96 客户端与 Unity 学习选题

- 只读对照本机 m96 客户端源码和当前原型。核对 UI 预制体绑定生成器与钓鱼结算窗、可预览的控件状态、Timeline 运行时角色轨绑定、特效缓存与回收，以及静态场景对象的四叉树检测和加载队列。
- 给出《石誓城》和《潮汐钓场》可以独立尝试的小例子，优先建议 UI 引用校验和守城动作轨。核对依据为编辑器入口、运行时代码及使用方。此次属于源码阅读，未运行 m96、测量性能或改动游戏代码。

### 2026-12-03 · 定位技能编辑器与 Just4Fun 演出系统

- 核对 PrototypeTesting 的 Cinematic Board、守城弹体说明，以及相邻 Just4Fun 的工程约定、System.md、Sequence Editor、演出 JSON 和 DamageReceiver。确认 Just4Fun 的窗口入口为 `Window > Just4Fun > Sequence Editor`，当前包含角色移动、镜头、音效与特效；在两工程的 Assets 中均未找到独立的技能编辑窗口。Just4Fun 的 GAS/FGameEffect.cs 为空文件。
- 提出复用演出时间轴实现技能配置、作者指定命中帧和逐帧预览。此次定位为源码检查，未运行 Unity；按 Just4Fun 的 AGENTS.md 先提交方案审核，功能改动待确认。

### 2026-12-03 · 当前工程的 2D / 3D 技能编辑器与演出对帧

- 新增 [SkillSystem](Assets/System/SkillSystem/README.md)。可新建、保存技能资产，编辑多段攻击的帧号、伤害、半径和局部偏移，撤销修改，在隔离的预览场景拖帧查看模型、精灵和命中范围。[双段攻击示例](Assets/System/SkillSystem/TestCode/Skills/TwinStrike.asset) 含武器动画，第 4、12 帧分别出手。
- 将 [将军落锤](Assets/System/SkillSystem/TestCode/Skills/CitadelHammer.asset) 接入石誓城的将军预制体和三种敌兵的 2D 碰撞体；将 [近身斩](Assets/System/SkillSystem/TestCode/Skills/OrbitSlash.asset) 接入 Orbit Rogue 场景玩家。两个原型的生成工具同步绑定技能。Cinematic Board 新增「技能命中帧对齐」，可以预览任意起招时间下的角色与镜头姿态。
- 在 Unity 6000.6.0f1 实测新建/保存/重载、Undo、双段动画前后拖帧、跨帧补判、同帧多击、两种物理空间的图层和触发器过滤、复合碰撞体去重、中断，以及演出预览恢复。Play Mode 中将军第 6 帧使重装敌兵生命 65 → 35；近身斩第 3 帧使守卫生命 100 → 75，升级后第二击降到 38。另验证双段示例的 Animator 与两个命中帧同步。验证范围为当前工程的编辑器与 Play Mode，未导出独立游戏。

### 2026-12-08 · 沉没地窟 2.5D PvE 原型

- 在 [DungeonPrototype](Assets/System/DungeonPrototype/README.md) 新建 [SunkenVault](Assets/System/DungeonPrototype/TestCode/SunkenVault.unity)。斜俯视相机、WASD 地面移动和冲刺，实体走廊连接随机分岔房间。支持种子、房间数与尺寸、敌人数及固定或随机出生点。完成清房、选强化、首领、结算和重开流程。
- 核对当前工程已有 [SkillSystem 和技能编辑器](Assets/System/SkillSystem/README.md)，普攻及范围震击复用 SkillCaster 的 3D 判伤，资产由原窗口编辑。
- Unity 6000.6.0f1 完成编译和 Play Mode 脚本验证，覆盖固定种子、墙碰撞、走廊可通过、锁门、两个技能的实战判伤、奖励开门、首领胜利、失败及重开。检查了开局画面。验证范围为编辑器原型，未制作独立构建。

### 2026-12-09 · 沉没地窟界面与战斗反馈

- 为 [SunkenVault](Assets/System/DungeonPrototype/TestCode/SunkenVault.unity) 加入 uGUI 战斗 HUD，显示生命、房间目标和四个技能的冷却，另有可点击的清房奖励和胜败重开面板。技能、配置和进入场景的方式见 [原型说明](Assets/System/DungeonPrototype/README.md)。
- 在已有 SkillCaster 命中帧接入刀光、冰霜环与命中火花，增加冲刺残影、护盾和受伤闪屏。Q 冰霜震击使目标减速 1.6 秒，E 护盾在 2.2 秒内挡一次伤害。敌人与首领先显示红色攻击范围，再按实际位置判伤。战斗线条共用固定池。
- Unity 6000.6.0f1 编译及 Play Mode 场景验证通过。检查了 1280×720 的 HUD、冰霜命中、奖励和结算画面。脚本验过减速、护盾挡一击、走出首领预警圈、奖励按钮、胜败和重开，验证期间 Console 无错误。角色和地牢仍使用原型几何模型。

### 2026-12-09 · 建立仓库文档导航

- 在 [AGENTS.md](AGENTS.md) 加入任务导航，建立 [ARCHITECTURE.md](ARCHITECTURE.md) 与 [docs](docs/index.md) 文档目录。整理架构、界面、设计和执行计划入口，并链接现有模块说明。
- 为 [6 个玩法原型](docs/product-specs/index.md)梳理核心循环、场景与源码入口，为 [18 个系统与技术实验](docs/systems/index.md)记录职责、运行流程、演示或验证入口。
- 静态检查通过。核对了 21 份 Markdown 的入口可达性、231 个文档和导航内的本地链接及锚点，并用实际模块目录核对覆盖范围。本次工作仅涉及文档，Unity 运行验证未执行。文档交付无待办事项。

### 2026-12-09 · 添加 GitHub 仓库 README

- 新增根目录 [README.md](README.md)，概述 6 个玩法原型与 18 个系统和技术实验，并提供 Unity 打开方式及文档导航。
- 核对了 README 的 13 个本地链接和项目编辑器版本。仅涉及文档，未运行 Unity，无待办事项。
