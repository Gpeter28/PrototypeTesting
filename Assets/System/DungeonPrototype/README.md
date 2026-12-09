# 沉没地窟

打开 [SunkenVault.unity](TestCode/SunkenVault.unity) 后点击 Play，也可从 Unity 菜单 `Tools > Peter28 > Dungeon Prototype > Create or Open` 打开。

- WASD 沿地面移动，鼠标瞄准。战斗中按住左键连续挥砍，Q 释放范围冰霜震击，使敌人减速 1.6 秒。E 开启护盾，在 2.2 秒内挡一次攻击。空格冲刺，R 重开。
- 走进房间后门会关闭。清房后点击奖励，或按 1 提高本局伤害、按 2 恢复生命，然后从任一已打开的门继续。红色地面标记首领房，击败守卫通关。
- 在 [DungeonSettings](TestCode/DungeonSettings.asset) 调整房间数、房间尺寸、普通房敌人数和局部出生点。关闭 Random Seed 后使用 Seed 复现地图。关闭 Random Spawn Positions 后按列表顺序选点。候选点不足时会用房内备用点补齐。
- 普攻和震击是现有 SkillSystem 的技能资产。双击 [VaultSlash](TestCode/VaultSlash.asset) 或 [VaultPulse](TestCode/VaultPulse.asset) 打开技能编辑器，可调命中帧、伤害、半径和偏移。输入、冷却和冲刺由原型管理。画面下方显示血量和四个技能的冷却。敌人攻击前的红圈显示判伤范围，可移出红圈或用冲刺躲避。

这是单人试玩场景，使用几何占位模型。
