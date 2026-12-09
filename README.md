# PrototypeTesting

PrototypeTesting 是一个 Unity 6 原型项目，用来试玩不同的游戏机制，以及验证能跨原型复用的系统。仓库目前包含 6 个玩法原型和 18 个系统与技术实验。

## 玩法原型

| 原型 | 玩法 |
| --- | --- |
| [石誓城 · 城门守卫](docs/product-specs/swarm-demo.md) | 控制骑士抵御四波攻势，拾取经验选升级卡，组合弹幕和守军支援。 |
| [潮汐钓场](docs/product-specs/fishing-demo.md) | 从小镇出发钓鱼，出售渔获，再到工坊升级鱼群、钓具和自动钓手。 |
| [Orbit Rogue](docs/product-specs/orbit-rogue.md) | 在 3D 遗迹中用近战与冲刺应对三波敌人，波间选择强化。 |
| [VECTOR 竞技场](docs/product-specs/vector-arena.md) | 用冲刺、滑铲和空中转向穿过竞技场，以第一人称射击清除三波哨兵。 |
| [Salvage Protocol · 星际打捞](docs/product-specs/space-incremental.md) | 驾驶战机出航，击落敌机并打捞残骸，返航结算后永久改装。 |
| [沉没地窟](docs/product-specs/sunken-vault.md) | 在 2.5D 地牢中探索分岔路线，清房选择强化，最后挑战首领。 |

## 系统与技术实验

共用系统包括事件、技能判伤、Buff、升级树、天赋树、教程、UI 布局、对话与演出。独立演示还覆盖 3D 建造、战争迷雾、ECS 移动和格子背包存储对比。[系统索引与演示入口](docs/systems/index.md)

## 打开项目

1. 用 Unity Hub 将仓库根目录添加为本地项目，并使用 Unity **6000.6.0f1** 打开。[编辑器版本](ProjectSettings/ProjectVersion.txt)
2. 从上方玩法页或[系统索引](docs/systems/index.md)找到场景，在 Unity 的 Project 窗口打开。
3. 点击 **Play** 开始试玩。只提供编辑器工具或验证脚本的模块，按各自页面的入口操作。

## 仓库文档

- [项目架构](ARCHITECTURE.md)介绍代码目录、场景与跨模块调用。
- [文档索引](docs/index.md)汇总玩法、系统、设计、界面和执行计划。
- [AGENTS.md](AGENTS.md)记录仓库导航和代码约定。
- [原型总览与操作记录](PROJECT_LOG.md)记录项目现状和验证结果。
