# 石誓城 · 城门守卫

[玩法索引](index.md) · [Unity 场景](../../Assets/Scenes/FissionDemo.unity) · [原有操作说明](../../Assets/SwarmDemo/README.md)

## 核心循环

按 Enter 出城。移动和冲刺避敌，自动射击或按住右键瞄准，捡经验选卡并启用支援。四波攻势中存活 180 秒。

## 运行逻辑

`DemoGame` 协调阶段、升级和结算。`CitadelAssault` 调度攻势与波间经验回收。`WeaponController` 发射，经 `HitResolver` 处理伤害与弹体命中效果。`TownVisitController` 处理进城与回到战场。

城门没有单独耐久，城内骑士营地目前是养成占位。

| 查找内容 | 入口 |
| --- | --- |
| 阶段与结算 | [DemoGame.cs](../../Assets/Scripts/Games/Prototype/SwarmDemo/Scripts/DemoGame.cs) |
| 攻势 | [CitadelAssault.cs](../../Assets/Scripts/Games/Prototype/SwarmDemo/Scripts/World/CitadelAssault.cs) |
| 城镇切换 | [TownVisitController.cs](../../Assets/Scripts/Games/Prototype/SwarmDemo/Scripts/World/TownVisitController.cs) |
| 弹体机制 | [ProjectileArchitecture.md](../../Assets/SwarmDemo/ProjectileArchitecture.md) |
| 教程验证 | [VerifyStonewatchTutorialGate.cs](../../Assets/Scripts/Games/Prototype/SwarmDemo/TestCode/Editor/VerifyStonewatchTutorialGate.cs) |

## 相关系统

[教程](../systems/interaction.md#tutorialsystem) · [技能](../systems/combat-and-growth.md#skillsystem) · [界面切换](../FRONTEND.md)
