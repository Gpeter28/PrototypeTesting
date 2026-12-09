# Salvage Protocol · 星际打捞

[玩法索引](index.md) · [Unity 场景](../../Assets/System/SpaceIncremental/TestCode/SpaceIncremental.unity) · [原有操作说明](../../Assets/System/SpaceIncremental/README.md)

## 核心循环

空格出航，移动接敌并自动攻击，拾取残骸填充货舱。R 返航或燃料耗尽时全额结算，船体耗尽时结算一半，收入用于永久改装。

## 运行逻辑

`SpaceGame` 协调输入、固定步战斗与渲染。`SpaceCombatWorld` 在独立 ECS World 中管理批量战斗。`SpaceSession` 管理局内消耗、结算和购买，候选进度保存成功后再提交并通知 HUD。

局内货舱与永久进度分开。战斗数据批量渲染，存档版本和恢复逻辑由 `SpaceSaveRepository` 负责。

| 查找内容 | 入口 |
| --- | --- |
| 场景协调 | [SpaceGame.cs](../../Assets/System/SpaceIncremental/Runtime/SpaceGame.cs) |
| 会话 | [SpaceSession.cs](../../Assets/System/SpaceIncremental/Runtime/Domain/SpaceSession.cs) |
| 战斗 World | [SpaceCombatWorld.cs](../../Assets/System/SpaceIncremental/Runtime/Combat/SpaceCombatWorld.cs) |
| 存档服务 | [SpaceSaveRepository.cs](../../Assets/System/SpaceIncremental/Runtime/Domain/SpaceSaveRepository.cs) |
| 改装树 | [SpaceUpgradeTree.asset](../../Assets/System/SpaceIncremental/TestCode/Data/SpaceUpgradeTree.asset) |
| 历史验证 | [Verification.md](../../Assets/System/SpaceIncremental/TestCode/Verification.md) |

## 相关系统

[升级树](../systems/combat-and-growth.md#upgradetreesystem) · [事件](../systems/foundation.md#eventsystem) · [JSON](../systems/foundation.md#jsonstoragesystem)
