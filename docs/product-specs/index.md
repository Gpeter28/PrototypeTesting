# 玩法原型

[文档索引](../index.md) · [设计总览](../DESIGN.md) · [项目操作记录](../../PROJECT_LOG.md)

在 Unity 的 Project 窗口打开对应场景，再进入 Play Mode。各原型页包含核心循环、状态归属、源码和配置入口。

| 原型 | 对应模块 | 玩法 |
| --- | --- | --- |
| [石誓城 · 城门守卫](swarm-demo.md) | `SwarmDemo` | 按 Enter 出城。移动和冲刺避敌，自动射击或按住右键瞄准，捡经验选卡并启用支援。四波攻势中存活 180 秒。 |
| [潮汐钓场](fishing-demo.md) | `FishingDemo` | 进入小镇，左侧工坊升级，右侧码头下钩。诱鱼、换饵或收竿，出售渔获后返回小镇。金币用于提高鱼群数量、捕获效率或雇用自动钓手。 |
| [Orbit Rogue](orbit-rogue.md) | `OrbitRogue` | 在遗迹中以近战和冲刺应对三波敌人。波间选择伤害、速度或生命强化，末波包含强化敌人。 |
| [VECTOR 竞技场](vector-arena.md) | `FPSSystem` | 按 Enter 开始。用冲刺、滑铲、跳跃和空中转向穿越竞技场，用步枪清掉三波哨兵。 |
| [Salvage Protocol · 星际打捞](space-incremental.md) | `SpaceIncremental` | 空格出航，移动接敌并自动攻击，拾取残骸填充货舱。R 返航或燃料耗尽时全额结算，船体耗尽时结算一半，收入用于永久改装。 |
| [沉没地窟](sunken-vault.md) | `DungeonPrototype` | 沿实体走廊进入分岔房间，清敌后选强化，最终击败首领。使用近战、冰霜震击、冲刺与护盾处理范围预警。 |
