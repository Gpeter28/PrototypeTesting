# 战斗与成长

[系统索引](index.md) · [项目架构](../../ARCHITECTURE.md)

## BuffSystem

**限时效果**。定义提供叠加、持续时间和效果配置；运行实例按来源管理、更新计时和执行周期效果。移除或驱散时清理已施加效果。

[源码入口](../../Assets/Scripts/System/BuffSystem/Runtime/BuffInstance.cs) · [演示场景](../../Assets/Scenes/BuffSystemDemo.unity) · [模块说明](../../Assets/Scripts/System/BuffSystem/README.md)

## SkillSystem

**技能编辑与判伤**。技能资产定义动画、帧率与多次命中帧。施放时 `SkillPlayback` 推进帧，命中帧从施放方位计算局部偏移，按 2D 圆形或 3D 球形查找接收者。

[源码入口](../../Assets/System/SkillSystem/Runtime/SkillCaster.cs) · [双段攻击资产](../../Assets/System/SkillSystem/TestCode/Skills/TwinStrike.asset) · [模块说明](../../Assets/System/SkillSystem/README.md)

## UpgradeTreeSystem

**放射状升级树**。树资产给出节点 ID、前置、条件、价格与效果。规则根据当前等级和进度判断购买，并供编辑器和运行时图形展示读取。钓鱼和星际打捞分别维护各自树资产和进度。

[源码入口](../../Assets/Scripts/System/UpgradeTreeSystem/Runtime/UpgradeTreeRules.cs) · [钓鱼升级树](../../Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Data/FishingUpgradeTree.asset) · [模块说明](../../Assets/Scripts/System/UpgradeTreeSystem/README.md)

## TalentTreeSystem

**分层天赋树**。从角色等级获得点数，按累计投入开放层级并校验技能互斥。退款前检查依赖，配置和玩家状态由天赋树存储封装。

[源码入口](../../Assets/Scripts/System/TalentTreeSystem/Runtime/TalentTreeSession.cs) · [演示场景](../../Assets/Scripts/System/TalentTreeSystem/TestCode/TalentTreeSystem.unity)
