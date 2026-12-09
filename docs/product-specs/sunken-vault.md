# 沉没地窟

[玩法索引](index.md) · [Unity 场景](../../Assets/System/DungeonPrototype/TestCode/SunkenVault.unity) · [原有操作说明](../../Assets/System/DungeonPrototype/README.md)

## 核心循环

沿实体走廊进入分岔房间，清敌后选强化，最终击败首领。使用近战、冰霜震击、冲刺与护盾处理范围预警。

## 运行逻辑

`DungeonRun` 管理玩家、房间、奖励和结束状态，`DungeonLayout` 负责布局，`DungeonEnemy` 推进敌人的攻击和预警。`SkillCaster` 提供攻击命中帧，HUD 显示技能冷却及当前房间目标。

当前为 2.5D 单人 PvE 原型，场地与角色使用原型几何模型。

| 查找内容 | 入口 |
| --- | --- |
| 一局调度 | [DungeonRun.cs](../../Assets/System/DungeonPrototype/Runtime/DungeonRun.cs) |
| 布局 | [DungeonLayout.cs](../../Assets/System/DungeonPrototype/Runtime/DungeonLayout.cs) |
| 敌人与预警 | [DungeonEnemy.cs](../../Assets/System/DungeonPrototype/Runtime/DungeonEnemy.cs) |
| 设置 | [DungeonSettings.cs](../../Assets/System/DungeonPrototype/Runtime/DungeonSettings.cs) |

## 相关系统

[技能](../systems/combat-and-growth.md#skillsystem) · [界面](../FRONTEND.md)
