# Orbit Rogue

[玩法索引](index.md) · [Unity 场景](../../Assets/System/OrbitRogue/TestCode/OrbitRogue.unity) · [原有操作说明](../../Assets/System/OrbitRogue/README.md)

## 核心循环

在遗迹中以近战和冲刺应对三波敌人。波间选择伤害、速度或生命强化，末波包含强化敌人。

## 运行逻辑

`OrbitGame` 管理敌群、波次、强化选择与胜败。`OrbitPlayer` 处理近战和移动，左键攻击经 `SkillCaster` 于技能第 3 帧执行 3D 范围判伤。`OrbitCamera` 处理旋转视角。

当前为固定场地单局。角色使用朝向镜头的像素图。

| 查找内容 | 入口 |
| --- | --- |
| 波次与奖励 | [OrbitGame.cs](../../Assets/System/OrbitRogue/Runtime/OrbitGame.cs) |
| 玩家与技能 | [OrbitPlayer.cs](../../Assets/System/OrbitRogue/Runtime/OrbitPlayer.cs) |
| 镜头 | [OrbitCamera.cs](../../Assets/System/OrbitRogue/Runtime/OrbitCamera.cs) |
| 场景生成 | [OrbitDemoBuilder.cs](../../Assets/System/OrbitRogue/TestCode/Editor/OrbitDemoBuilder.cs) |

## 相关系统

[技能](../systems/combat-and-growth.md#skillsystem) · [界面](../FRONTEND.md)
