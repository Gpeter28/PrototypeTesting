# 潮汐钓场

[玩法索引](index.md) · [Unity 场景](../../Assets/Scripts/Games/Prototype/FishingDemo/TestCode/FishingDemo.unity) · [原有操作说明](../../Assets/Scripts/Games/Prototype/FishingDemo/README.md)

## 核心循环

进入小镇，左侧工坊升级，右侧码头下钩。诱鱼、换饵或收竿，出售渔获后返回小镇。金币用于提高鱼群数量、捕获效率或雇用自动钓手。

## 运行逻辑

`FishingGame` 协调小镇、水下输入、鱼群与界面。`FishingSession` 推进抛钩、诱鱼能量、获鱼、回港及节点购买。成长树保存常驻成长，自动换饵另由设置存储。

调数值时区分当前鱼群数量、目标种群规模和补充速度。工坊关闭后保留小镇位置。

| 查找内容 | 入口 |
| --- | --- |
| 场景协调 | [FishingGame.cs](../../Assets/Scripts/Games/Prototype/FishingDemo/Runtime/FishingGame.cs) |
| 会话规则 | [FishingSession.cs](../../Assets/Scripts/Games/Prototype/FishingDemo/Runtime/FishingSession.cs) |
| 成长图资产 | [FishingUpgradeTree.asset](../../Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Data/FishingUpgradeTree.asset) |
| 设置迁移验证 | [VerifyFishingSettings.cs](../../Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Editor/VerifyFishingSettings.cs) |

## 相关系统

[升级树](../systems/combat-and-growth.md#upgradetreesystem) · [设置](../systems/foundation.md#settingssystem) · [教程](../systems/interaction.md#tutorialsystem)
