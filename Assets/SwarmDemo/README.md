# 裂变协议 / Fission Demo

Unity 6000.6.0f1，2D 俯视角自动射击生存 Demo。无需下载美术素材。

## 启动

打开 `Assets/SwarmDemo/Scenes/FissionDemo.unity`，点击 Unity Play，再按 Enter 或点击「开始生存」。
也可以从 `Tools > Swarm Demo > Create or Open Demo` 打开场景。

| 操作 | 按键 |
| --- | --- |
| 移动 | WASD / 方向键 / 手柄左摇杆 |
| 射击 | 自动瞄准范围内最近敌人并射击 |
| 选择升级 | 1 / 2 / 3 或鼠标点击 |
| 暂停 / 继续 | Esc |
| 静音 | M |
| 快速体验组合 | F1，每局一次：三发散射、穿透 +2、两发分裂 |
| 结束后重开 | R 或鼠标点击 |

目标：存活 180 秒。敌人死亡掉落青色经验，靠近后自动吸附；升级暂停战斗并提供最多三个不重复的强化选项。
普通敌人、快速敌人、重型敌人随时间逐步登场。场地有边界，生命归零即失败。

## 强化规则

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
- `Data/StarterProjectile.asset`：速度、寿命、累计飞行距离、基础穿透、轨迹模板、精灵与颜色。
- `Data/StraightTrajectory.asset` / `Data/SineTrajectory.asset`：直线 / 正弦轨迹模板。默认直线；更换子弹资产的 trajectory 可体验正弦。
- `WeaponDefinition.cs`：共享武器定义；`Weapons/WeaponState.cs`：每局独立武器状态。
- `Weapons/WeaponController.cs`：自动瞄准和开火；`Weapons/ShotPattern.cs`：发射方向计算。
- `PlayerController.cs`：移动、受伤无敌时间。
- `ProjectilePool.cs`：只负责租借与归还，生成初始化交给 `Projectiles/Spawning/ProjectileSpawner.cs`。
- `EnemyAgent.cs`：追逐、轻量避让、受伤和死亡；经验吸附已拆到 `Actors/ExperienceOrb.cs`。
- `Presentation/ImpactPulse.cs`：独立的命中特效生命周期。
- `DemoGame.cs`：180 秒流程、刷怪、等级、强化选择、暂停和重开。
- `DemoHud.cs`：中文开始页、HUD、升级选择和结算页，按 1280×720 逻辑尺寸自适应。
- `DemoVisuals.cs` / `Editor/DemoSceneBuilder.cs`：程序生成精灵和场景。场景/资产由 Unity API 创建。

脚本已采用一个文件一个类型，子弹模块详见 [子弹架构说明](ProjectileArchitecture.md)。
子弹使用对象池，上限 700；敌人上限 130。敌人避让为 O(n²)，不适合直接扩展到上千敌人，后续可换为空间网格。
音效为程序生成短音，字体使用系统中文字体。当前针对 Windows 编辑器原型；尚未制作独立发行包或正式美术。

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
