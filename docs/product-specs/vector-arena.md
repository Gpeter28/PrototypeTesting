# VECTOR 竞技场

[玩法索引](index.md) · [Unity 场景](../../Assets/System/FPSSystem/TestCode/VectorArena.unity) · [原有操作说明](../../Assets/System/FPSSystem/TestCode/README.md)

## 核心循环

按 Enter 开始。用冲刺、滑铲、跳跃和空中转向穿越竞技场，用步枪清掉三波哨兵。

## 运行逻辑

`FpsSession` 管理开局、波次、暂停和胜败。`FpsInputBuffer` 缓冲输入，`FpsMotor` 推进移动。`FpsWeapon` 负责射击和弹药，`FpsEnemy` 负责追击及预警后发射。

会话与 HUD 属于场景演示，位于 `TestCode/`；移动、武器和敌人逻辑可从 `Runtime/` 查看。

| 查找内容 | 入口 |
| --- | --- |
| 场景会话 | [FpsSession.cs](../../Assets/System/FPSSystem/TestCode/FpsSession.cs) |
| 移动 | [FpsMotor.cs](../../Assets/System/FPSSystem/Runtime/FpsMotor.cs) |
| 武器 | [FpsWeapon.cs](../../Assets/System/FPSSystem/Runtime/FpsWeapon.cs) |
| 敌人 | [FpsEnemy.cs](../../Assets/System/FPSSystem/Runtime/FpsEnemy.cs) |
| 验证命令 | [FpsVerificationCommands.cs](../../Assets/System/FPSSystem/TestCode/Editor/FpsVerificationCommands.cs) |

## 相关系统

[界面](../FRONTEND.md)
