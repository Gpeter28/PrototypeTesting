# 石誓城 / 城门守卫

Unity 6000.6.0f1，2D 俯视角骑士守城生存 Demo。城外石砌关隘与城内市集采用俯视手绘地图。守卫戴红羽盔，友军穿蓝色罩袍，敌方重甲以披甲战马为轮廓。开局、城镇和升级界面使用羊皮纸、纹章与铜饰。

## 启动

打开 `Assets/Scenes/FissionDemo.unity`，点击 Unity Play，再按 Enter、手柄 Menu 或点击「出城迎敌」。
也可以从 `Tools > Swarm Demo > Create or Open Demo` 打开场景。

| 操作 | 按键 |
| --- | --- |
| 移动 | WASD / 方向键 / 手柄左摇杆 |
| 冲刺 | 左右 Shift 均可，或手柄 RB。沿移动方向冲刺，途中免伤，冷却 3 秒 |
| 射击 | 默认自动射击最近敌人。按住战场内的鼠标右键，或拨动右摇杆，可指定射击方向；松开后恢复自动瞄准 |
| 教程 | 首次出城依次练习走位、冲刺、亮框内瞄准、拾取经验。每一步只开放提示中的操作。按 H、按下左摇杆（L3）或点击教学按钮可跳过或重看 |
| 选择升级 | 1 / 2 / 3、鼠标点击，或手柄十字键选择后按 A |
| 暂停 / 继续 | Esc 或手柄 Menu |
| 进入城镇并暂停战场 | 点击左侧城门、按 T 或手柄 View |
| 返回战场并继续 | 城内点击返回按钮，按 Esc / T，或手柄 View / Menu |
| 静音 | M 切换声音，立即保存；下次进入本场景或潮汐钓场时沿用 |
| 快速体验组合 | F1，每局一次：三发散射、穿透 +2、两发分裂 |
| 支援卡测试 | F2 或右下角按钮；不消耗等级和经验 |
| 结束后重开 | R、手柄 Menu 或鼠标点击 |

目标：存活 180 秒。敌人死亡掉落青色经验，靠近后自动吸附；升级暂停战斗并提供最多三个不重复的强化选项。
前三波各有约 37 秒进攻和 8 秒整备。整备开始时停止增援，场上的经验石自动飞向守卫，残敌仍会战斗。第四波持续到 180 秒，生命归零即失败。

训练期间，鼠标可点击「跳过教学」。瞄准课另开放战场中央的金色亮框，需从框内按下右键，城门和征募按钮到训练结束后开放。自动弩和守军继续作战，获得的经验照常累计。达到升级条件时，三选一会在训练结束或跳过后打开。在 Unity Play 模式中重编脚本触发域重载时，本场会自动回到出城界面，已跳过或完成的教程仍保留该偏好。

在 Play 模式的出城界面运行 `Tools > Swarm Demo > Verify Tutorial Input` 可回归四步实操、禁区点击、跳过与重看。验证结束后恢复原教学偏好并返回出城界面。

| 波次 | 敌情与应对 |
| --- | --- |
| 前哨试探 | 城外右侧出现步兵，跟随友军前进，练习走位和拾取经验 |
| 疾兵突袭 | 金甲疾兵从上下侧翼直奔骑士，金色长条标记锁定的冲锋路线，横移或冲刺可避开 |
| 重甲推进 | 重甲兵近身时亮出橙色圆圈，撤出范围后可趁它收招反击 |
| 决战合围 | 正面重甲与上下夹击交替出现。两翼同时亮起金色预警时，可沿路线侧面冲出，再回身射击 |

## 战斗动作与特效

红羽骑士和守军按实际移动距离切换步伐。弩箭离弦时弩身后坐，弓手会拉弓再松弦；步兵与将军在近战出手时挥剑。对手也有各自的起手动作：斧兵接近时扬斧，疾兵压低姿态后沿金线突进，披甲骑兵举锤后在橙圈内砸地。

箭矢命中会沿飞行方向迸出火星；近战命中出现短促的斩痕；重击落地扬起尘土和碎石。击败敌兵时会飞出两片破盾。暂停、升级选择和进城会冻结场上的动作与特效，回到战斗时继续。

## 城门与城镇

城外的门楼与旗火比上一版缩小约 39%，城前留出两列四排的营区。八座营帐在首次出城的默认视野中完整可见。玩家作为骑士持弩迎敌，敌人从城外右侧、上方和下方进入，不会从城内生成。当前目标是守卫存活 180 秒；尚未加入独立城门耐久或敌人攻城结算。

点击城门后立即冻结战场，以不受暂停影响的时间平滑向左移动镜头。内城有街道、房屋和「骑士营地」养成入口图标，养成功能暂未实现。返回镜头到达战场后才恢复计时、刷怪、敌人、子弹和经验拾取，当前局的生命、等级和强化保留。升级选择、普通暂停和结算阶段不能进入城镇。

城门的五面垛口旗和门楣垂旗随风摆动，两座火盆各自闪动并映亮附近的石墙。进城后可以看到市集棚布起伏、铁匠炉火和两处烟囱升烟。逛内城时城外战斗仍然冻结。弩塔发射时弩臂回弹，炮塔开火时后坐，符文塔放电时晶石亮起；三种营帐成功派兵时才会掀动帐帘和旗尾。[城门与市镇实机动图](../Scripts/Games/Prototype/SwarmDemo/TestCode/StonewatchCityArchitecture.gif)

主画面按 16:9 适配，其他窗口比例留边，避免地图或 HUD 被裁掉。

- `Prefabs/CitadelWorld.prefab`：可点击城门、城外和内城地图、玩家起点和两个镜头位置。两幅地图在 `Art/Stonewatch/`。
- `Art/Heraldry/` 保存角色、塔楼、营帐和武器的小型透明精灵；`Art/Manuscript/` 保存卷首插画、城徽与升级图标。
- `Scripts/World/BattlefieldLayout.cs`：玩家活动边界与城外刷怪位置。
- `Scripts/World/CityGate.cs`：鼠标悬停反馈及城门点击。
- `Scripts/World/TownVisitController.cs`：暂停期间的镜头平移和画面比例适配。
- `Scripts/Presentation/TownHud.cs`：城门提示、城内养成图标及返回按钮。
- `DemoGame` 的新增阶段：EnteringTown → Town → LeavingTown → Playing。

`Tools/Swarm Demo/Apply Citadel Prototype` 用于应用守城主题和补建地图。日常调整直接编辑 Prefab 即可；此菜单会重新应用角色、HUD 和强化文案主题。

专项验证：在初始 Play 场景运行 `AgentScripts/VerifyCitadel.cs` 的 `VerifyCitadel.Main`。覆盖实际城门点击、20/80 构图、活动与生成边界、战场冻结、镜头切换、返回按钮和重复进出。

## 强化规则

### 城防支援

开局有 1 座箭塔和 8 座营帐，蓝色的步兵营已驻军，会派出第一批 3 名步兵。其余 7 座使用亚麻色帐布，选择对应的支援卡后，原处的营帐换上队色并开始派兵。右上角「驻营 1/8」显示当前进度。塔类支援卡仍在空塔位上建塔。[首次出城实机画面](../Scripts/Games/Prototype/SwarmDemo/TestCode/StonewatchBarracksOverview.jpg)

| 支援 | 默认效果 | 每局建筑上限 |
| --- | --- | --- |
| 箭塔 | 每 0.28 秒射一箭，伤害 5，射程 26 | 2，含开局赠送 |
| 炮塔 | 每 2.8 秒发射炮弹，伤害 38，爆炸半径 2.3 | 2 |
| 闪电塔 | 每 1.25 秒攻击，首跳伤害 16；最多命中 4 个不同敌人，跳跃距离 4，每跳保留 80% 伤害 | 2 |
| 步兵营地 | 每 8 秒补充 3 名步兵，每营最多同时在场 6 名；45 生命，近战伤害 10 | 4，含开局驻军 |
| 弓兵营地 | 每 10 秒补充 2 名弓兵，每营最多同时在场 4 名；28 生命，远程伤害 7 | 3 |
| 将军营地 | 派出 1 名将军；220 生命，近战伤害 30，范围 1.6；按 14 秒间隔补充，最多同时在场 1 名 | 1 |

防御塔建在城墙塔位，营地支援卡启用同兵种的下一座预备营。友军会主动寻找敌人，普通敌兵会攻击更近的友军，金甲侧袭队则专门追击骑士。阵亡不返还建筑名额，营地在后续出兵周期补员；建筑目前不可摧毁。友军击杀计入击败数，掉落的经验可就近拾取，也会在整备开始时自动回收。

F2 提供最多三张未满上限的支援卡，方便反复测试。全满后不再弹出选择。进入城镇、普通暂停和升级选择期间，塔、友军、出兵计时、炮弹和闪电表现一起冻结。支援攻击使用独立数值，不继承玩家的散射、分裂或命中追击。

资源仍统一使用 `UpgradeDefinition`，六个新增资产位于 `Data/Upgrades/`。修改攻击间隔、伤害、范围、弹射次数、每批数量、在场上限或补员间隔，可直接编辑相应资产。支援描述支持 `{damage}`、`{interval}`、`{radius}`、`{chains}`、`{wave}`、`{cap}` 和 `{spawn}`。

`Prefabs/SupportDirector.prefab` 配置默认建筑和部署位置；三塔、三营地、三兵种及 `LightningArc.prefab` 分别保存为独立 Prefab。`Tools/Swarm Demo/Add Support Cards` 补建这些资源并接入场景，保留已存在的支援资源设置。

专项验证：初始 Play 场景运行 `AgentScripts/VerifySupport.cs` 的 `VerifySupport.Main`，覆盖开局配置、炮塔范围伤害、闪电弹射、营地数量和补员、友军受伤、入城冻结以及支援卡上限。

### 玩家武器

- 扇形弹幕：每级 +2 发，增加 18 度总散射角，最多 3 级。
- 穿透：每级增加一个额外目标，最多 3 级。每颗子弹对同一敌人一生只结算一次。
- 分裂：原始子弹第一次命中时触发一次。第 1 级分裂为 2 发，之后每级 +1 发，最多 3 级。
- 分裂弹造成原子弹 50% 伤害，角度相对原方向在 ±25 度内均匀分布，不继承穿透、不再分裂，并排除触发分裂的敌人。
- 高能弹药：每级 +25% 基础伤害，最多 8 级。
- 快速装填：每级 +20% 基础射击频率，最多 3 级。
- 轻量驱动：每级 +0.8 移动速度，最多 3 级。
- 应急修复：恢复 30 点生命，上限 100；其他强化满级后仍可选择修复。
- 命中追击：每级 +1 发追击弹，最多 5 级。原始子弹每次有效命中（包括穿透命中、击杀）后，从命中位置向最近的其他敌人射出整批追击弹。
- 追击增伤：基础追击伤害 7，每级 +3.5，最多 8 级；解锁命中追击后才进入升级池。数量、主弹伤害与追击伤害分别成长。
- 追击弹为淡蓝色，发射时瞄准后直线飞行，不持续追踪；只搜索飞行可达距离内的存活敌人。没有目标时不发射。追击弹不穿透、不分裂、不触发追击；分裂弹也不触发追击。

## 代码与参数

- `Data/StarterWeapon.asset`：基础伤害、间隔、目标搜索射程、子弹配置引用。
- `Data/StarterProjectile.asset`：速度、寿命、累计飞行距离、基础穿透、轨迹模板；默认外观在 `Prefabs/Projectile.prefab` 中编辑。
- `Data/StraightTrajectory.asset` / `Data/SineTrajectory.asset`：直线 / 正弦轨迹模板。默认直线；更换子弹资产的 trajectory 可体验正弦。
- `WeaponDefinition.cs`：共享武器定义；`Weapons/WeaponState.cs`：每局独立武器状态。
- `Weapons/WeaponController.cs`：自动瞄准和开火；`Weapons/ShotPattern.cs`：发射方向计算。
- `PlayerController.cs`：移动、受伤无敌时间。
- `ProjectilePool.cs`：只负责租借与归还，生成初始化交给 `Projectiles/Spawning/ProjectileSpawner.cs`。
- `EnemyAgent.cs`：追逐、轻量避让、受伤和死亡；经验吸附已拆到 `Actors/ExperienceOrb.cs`。
- `Presentation/ImpactPulse.cs`：独立的命中特效生命周期。
- `DemoGame.cs`：180 秒流程、刷怪、等级、强化选择、暂停和重开。
- `DemoHud.cs`：更新 Canvas 文字、进度条、面板状态和按钮回调，布局在 `Prefabs/Hud.prefab`，按 1280×720 逻辑尺寸自适应。
- `Presentation/UpgradeCardView.cs`：将强化资产绑定到卡片的名称、说明、图标和等级。
- `Editor/DemoSceneBuilder.cs` / `Editor/DemoPrefabMigration.cs`：编辑器资源创建工具。运行时使用已保存的 Prefab，不再通过代码搭建可见物体或绘制 IMGUI 界面。

## 修改界面、外观和强化

- 双击 `Prefabs/Hud.prefab` 修改开始页、顶部状态栏、强化面板、暂停页和结算页。编辑隐藏面板时可临时开启其 GameObject；游戏运行时会按阶段切换。保留根节点 DemoHud 的组件引用。
- 双击 `Prefabs/UpgradeCard.prefab` 修改卡片公共样式，Hud 内的三张卡片是它的嵌套实例。
- 界面布局统一在 Prefab 中维护，旧界面生成、TMP 转换及字体生成工具已移除。场景工具直接引用现有 `Hud.prefab`；`DemoHud`、`TownHud`、`SupportHud` 和 `UpgradeCardView` 继续负责运行时刷新及交互。中文字体资源保留。
- 玩家、三种敌人、子弹、经验球、命中光圈和场地也分别有 Prefab。Sprite、颜色、子节点布局可直接在 Inspector 编辑，场景中的 DemoGame 已引用对应资源。
- 15 种强化统一使用 `Scripts/Upgrades/UpgradeDefinition.cs` 这个 ScriptableObject 类型，每种强化一个 `Data/Upgrades/*.asset`。名称、描述、图标、主题颜色、等级上限、前置强化、每级数值、次级子弹和城防支援参数均在资产中配置。
- `FollowUpCount.asset` 控制追击数量和弹色；`FollowUpPower.asset` 控制基础伤害与每级增伤，并引用数量强化作为解锁前置。`Split.asset` 控制分裂数量、伤害比例、角度和弹色。
- 描述支持 `{value}`（每级数值）、`{percent}`（比例乘 100）、`{base}`（基础值）、`{angle}`（每级角度）、`{firstCount}`（首次分裂数量）和 `{splitPercent}`（分裂伤害百分数）。百分号由描述文本自行添加。
- Create 菜单中的 `Swarm Demo/Upgrade` 可创建同类型资产。当前 15 种机制各对应唯一 UpgradeKind；新增机制仍需扩展枚举和应用逻辑。武器等级保存在 WeaponState，已部署建筑数量保存在 SupportDirector，不写回共享资产。
- `Tools/Swarm Demo/Create Prefabs and Upgrade Assets` 可补建非界面资源；已存在的 Prefab 和强化资产会保留。界面 Prefab 不再由代码重建，缺失时需恢复已保存的资源。

本文列出的强化数值为当前资产默认值，可在 Inspector 调整。

脚本已采用一个文件一个类型，子弹模块详见 [子弹架构说明](ProjectileArchitecture.md)。
子弹使用对象池，上限 700；敌人上限 130。敌人避让为 O(n²)，不适合直接扩展到上千敌人，后续可换为空间网格。
音效为程序生成短音，界面统一使用 TextMeshProUGUI。中文字体源文件在 Art/DemoChinese.ttf，TMP 字体与 SDF 图集在 Art/DemoChinese SDF.asset，支持动态补充字形。当前针对 Windows 编辑器原型；尚未制作独立发行包或正式美术。

## 验证

编译通过。在 Play 模式的初始场景运行：

```powershell
unity command run_script --file AgentScripts/VerifyDemo.cs --entry VerifyDemo.Main --project-path G:/src/Unity6/PrototypeTesting --format json
```

该测试会接管当前局并改变胜负状态，运行后重新开始或退出 Play 即可。
覆盖：散射对称性、高速命中与擦边未命中、穿透 +2、单次分裂、子弹回收复用、同目标只伤害一次、
快照和共享资产不变、升级选项唯一、选择后恢复时间、暂停恢复、失败和胜利状态。

重新开始到初始界面后，还可运行架构验证：

```powershell
unity command run_script --file AgentScripts/VerifyProjectileArchitecture.cs --entry VerifyProjectileArchitecture.Main --project-path G:/src/Unity6/PrototypeTesting --format json
```

覆盖：共享快照但独立状态、距离截断、重复归还保护、复用完整重置、寿命回收、轨迹模板快照、
曲线累计距离、同阵营过滤、分裂继承和生成排除目标。两个测试都会接管当前局，结束后请重开。

这是一版玩法原型，尚未完成完整三分钟平衡测试和大规模性能压测。

追击专项验证（同样在初始 Play 场景运行，结束后重开）：

```powershell
unity command run_script --file AgentScripts/VerifyFollowUp.cs --entry VerifyFollowUp.Main --project-path G:/src/Unity6/PrototypeTesting --format json
```

Prefab 与强化配置验证（初始 Play 场景，需要 Game 视图持续渲染）：

```powershell
unity command run_script --file AgentScripts/VerifyPrefabDemo.cs --entry VerifyPrefabDemo.Main --project-path G:/src/Unity6/PrototypeTesting --format json
```

覆盖真实 Prefab 引用、15 种持久化强化资产、UI 射线和点击、卡片数据绑定、暂停与结算，以及克隆资产修改后的数量、伤害、角度和只读快照。测试不会修改共享强化资产。
