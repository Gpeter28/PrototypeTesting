# 项目架构

[仓库入口](AGENTS.md) · [文档索引](docs/index.md) · [玩法原型](docs/product-specs/index.md) · [系统与技术实验](docs/systems/index.md)

## 代码和资源在哪里

| 路径 | 职责 |
| --- | --- |
| [Assets/System](Assets/System) | 新系统与部分玩法原型的模块根目录。模块可含运行时代码、配置、演示场景和验证工具。 |
| [Assets/Scripts/System](Assets/Scripts/System) | 已有共用模块，包括事件、成长树、存储、对话和演出。按系统索引使用当前实际路径。 |
| [Assets/Scripts/Games/Prototype](Assets/Scripts/Games/Prototype) | 潮汐钓场和石誓城的玩法实现。石誓城的配置、预制体和美术另见 [Assets/SwarmDemo](Assets/SwarmDemo)。 |
| [Assets/Scenes](Assets/Scenes) | 石誓城、基础场景和部分早期系统演示的入口。其他场景位于各模块的 `TestCode/`。 |
| [ProjectSettings](ProjectSettings) 与 [Packages](Packages) | Unity [编辑器版本](ProjectSettings/ProjectVersion.txt)、[构建场景](ProjectSettings/EditorBuildSettings.asset)和[项目包](Packages/manifest.json)。 |

## 从场景追到逻辑

1. 从原型或系统页打开对应场景。根据场景所挂组件，追到驱动一局或一次演示的入口。
2. 从入口区分局内状态、可调配置和持久进度。例如星际打捞由 `SpaceGame` 协调输入与战斗，`SpaceSession` 管理出航和结算，`SpaceSaveRepository` 负责进度落盘。[星际打捞调用链](docs/product-specs/space-incremental.md)
3. 修改共用行为时同时检查调用方和验证入口。场景、数据、生成工具与检查脚本的具体位置见对应模块页。

## 跨模块调用

| 调用方 | 共用机制 | 交接点 |
| --- | --- | --- |
| 石誓城、潮汐钓场 | 教程、窗口布局、设置 | 教程给出操作许可，原型负责推进步骤和切换玩法阶段。窗口管理器处理显示与返回。静音使用共用设置。 |
| 石誓城、Orbit Rogue、沉没地窟 | 技能播放与命中 | 技能配置提供命中帧。施放方提供位置、方向和交互目标；战斗逻辑消费命中结果。 |
| 潮汐钓场、星际打捞 | 放射状升级树 | 原型各自提供节点资产、货币和进度；购买条件及效果由共用规则处理。 |
| 星际打捞、天赋树 | JSON 存储 | 底层负责文件读写，调用者定义自己的进度数据和恢复逻辑。 |
| 星际打捞 HUD、音频管理 | 强类型事件 | 会话变化通知 HUD；音频宿主接收播放事件并调度后端。 |
| 分支对话、演出时间轴 | 镜头过渡与命中帧对齐 | 对话动作调用摄像机控制。演出编辑器可用技能命中帧定位角色与镜头。 |

共用机制的源码、演示场景和验证方式见[系统索引](docs/systems/index.md)。跨框架窗口及输入处理见[界面导航](docs/FRONTEND.md)。
