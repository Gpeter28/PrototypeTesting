# 星际增量原型：系统与实现决策

设计日期：2026-10-23。目标是用 PrototypeTesting 已有基础，建立可扩展的增量游戏骨架，第一阶段以原创占位战机表现，借鉴 Groove Core 的大量单位技术和 Shelldiver 的短轮采集成长循环。

## 先确定游戏，而不是先选技术

核心循环：船坞准备 → 消耗燃料出航 → 自动射击敌群、打捞残骸 → 货舱或燃料形成返航压力 → 回港一次性结算 → 购买永久能力 → 下一轮更高效率。

第一阶段刻意保持一张星域和一种可出售残骸。它需要验证的增长来自伤害、射速、燃料、货舱、船体和自动化，而不是仅把敌人血量无限放大。新增区域、矿物、任务和专用工具以后，通过稳定内容 ID 扩展；不以数组下标存长期进度。

Groove Core 的现有逆向报告主要证明敌机 Mass 批处理、二维邻域网格和 Niagara 数组表现；波次、升级、Career 和存档字段提供了玩法结构线索，未恢复完整公式。Shelldiver 的官方介绍支持采集、出售、资源拆解、技能树和深度解锁，并不证明它有离线收益。增量游戏不必从第一阶段就变成离线挂机。

## 现有系统：能力、用途与边界

目前通用系统实际位于 `Assets/Scripts/System/`；工作区正在进行目录重组。新内容遵守本项目约定，统一放在 `Assets/System/SpaceIncremental/`，不回滚或搬动既有文件。

| 系统 | 当前已经能处理 | 选择及接入方式 | 仍然欠缺 |
| --- | --- | --- | --- |
| EventSystem | 强类型事件、owner 订阅清理、同步快照派发、异常隔离 | 会话变化后通知 HUD；新订阅者先读当前状态 | 主线程使用，不能从 Jobs 直接发布；不发送逐弹事件 |
| UpgradeTreeSystem | 稳定节点 ID、多级购买、价格增长、All/Any 前置、章节/标记/计数器条件、效果汇总、编辑器 | 为战机建立独立升级树与状态；直接复用规则 | 单 int 货币与字符串属性键，尚非多资源或大数经济 |
| JsonStorageSystem | DTO JSON、临时文件、原子替换 | 包装为专用版本存档服务；新增备份、校验、恢复及未来版本拒绝写入 | 现有工具没有通用迁移、槽位或云同步 |
| TalentTreeSystem | 点数、互斥、退款、重置、合法状态恢复 | 后续用于流派/重置天赋 | 第一阶段不接入；避免和同一永久升级树重复记账 |
| BuffSystem | 来源管理、叠层、持续时间、DOT/AOE、属性接口、手动统一计时 | 后续少量关键对象使用；群体效果需批量数据适配 | 不能给每架普通敌机挂一个 BuffComponent 后声称高性能 |
| SwarmDemo 弹体 | 轨迹、碰撞、伤害、命中效果、表现与回收职责拆分 | 复用职责设计；新战斗模块不依赖 DemoGame/EnemyAgent | 现有碰撞仍全扫描，效果接口与 Demo 紧耦合；不是通用弹幕库 |
| ECSExample | Entities 6.6.0、组件查询、Archetype/Chunk 概念及临时 World 验证 | 复用已安装技术和代码习惯，为战斗建立独立 World | 不是现成战斗框架，没有 Jobs/Burst/ECB/实体渲染管线 |
| InventoryStorageSystem | 正方形物品占用数据结构及基准 | 当前货舱只需计数和价值，不接格子算法 | 没有物品定义、堆叠、装备、所有权交易 |
| Camera/Dialogue/Cinematic | 镜头过渡、对话、输入租约、演出 | 后续站点与剧情解锁再接入 | 首个战斗闭环无需全部系统参与 |
| LoopScrollSystem | 长列表展示和演示池接口 | 后续图鉴/装备列表复用 | 不能视作通用资源池 |

源码入口分别为 `Assets/Scripts/System/<系统名>/Runtime/`，ECSExample 和 InventoryStorageSystem 位于 `Assets/System/`。旧 README 中的迁移前路径不代表当前实际文件位置。

## 哪些使用 ECS

采用混合架构。大量敌机、弹体的位置和寿命放入独立 Entities World，集中执行固定步模拟；二维空间网格筛选分离、索敌和子弹碰撞候选。表现读取快照，按类别分批实例化绘制，不创建逐敌机/逐弹体 GameObject。

第一阶段使用主线程 EntityManager 集中模拟，以验证状态、查询算法、生命周期和表现边界。它是实际 ECS 数据，不是 Jobs/Burst 性能方案，也没有借用 ECSExample 的 OnGUI 绘制。ECS 本身不会消除 O(敌人×子弹)；网格和扫掠是首先必须解决的问题。

钱包、升级购买、结算、存档、输入和 UI 留在普通 C# / MonoBehaviour。它们数量小、有事务和资源引用需求，转成实体会增加同步成本。事件只在领域状态改变之后发布；Jobs 后续通过结果缓冲交给主线程提交领域命令。

迁移到 Jobs/Burst 的条件：在目标设备的 Development Player 中，比较 200/1200/5000 敌机和不同弹体数、分布密度，测量模拟、网格、数据读回、渲染和 GC。先以 60 FPS 的 16.67 ms 为整帧预算，再按实际瓶颈分配。不能根据编辑器平均 FPS 或有 ECS 就承诺上万单位性能。

后续顺序：持久 Native 容器和分配预算 → 空间网格构建 Job → 无写冲突的移动/分离 Job → 命中请求归并 → ECB 统一生命周期 → 渲染上传。复杂 Boss 和少量交互对象可以继续 GameObject。只有上传/剔除成为瓶颈时，再评估 Entities Graphics 或 indirect rendering。

## 模块与真源

```mermaid
flowchart LR
    Input[输入 / UI 命令] --> Game[SpaceGame 协调器]
    Game --> Session[SpaceSession 领域规则]
    Session --> Meta[SpaceProgress 永久状态]
    Session --> Upgrade[既有 UpgradeTreeRules]
    Session --> Save[SpaceSaveRepository / JsonStorage]
    Session --> Events[既有 EventSystem]
    Events --> HUD[UI Toolkit HUD]
    Game --> Combat[独立 SpaceCombatWorld]
    Combat --> Result[每步击杀 / 价值 / 伤害结果]
    Result --> Session
    Combat --> View[复用快照 / 批量渲染]
```

- `Runtime/Domain/`：配置、阶段、纯会话规则、进度 DTO、存档服务。复用既有普通程序集中的系统。
- `Runtime/Combat/`：独立程序集，仅依赖 Entities/Collections/Mathematics 与 Unity API；不依赖领域、HUD 或 DemoGame。
- `Runtime/`：输入、固定步时钟、生成调度、表现桥与 UI。这里只协调，不另存一份永久钱包。
- `TestCode/`：测试场景、配置、升级树、原创程序网格、材质与 UI 样式。
- `TestCode/Editor/`：安全生成工具与独立验证，不进入运行时构建。

配置 SO 是设计数据；进度 DTO 是持久状态；会话是未结算局内数据；Entity ID 只在当前 World 内有效，不写入存档。

## 规则和提交顺序

1. 船坞才能出航或购买；出航建立属性快照并重置局内货舱、燃料、船体和敌群。
2. 武器自动瞄准附近目标，玩家通过移动控制接敌和规避。击杀残骸自动打捞，每架消耗一个货舱格；满仓后仍可战斗，但额外残骸不加入货舱。
3. 主动返航或燃料耗尽以全额结算；船体耗尽紧急撤离，以一半残骸价值结算。首次结算方式确定后不可切换。
4. 收益只在结算时进入永久钱包。先生成候选进度，持久化成功后再提交并通知；失败保持待结算，可重试，不能重复领取。
5. 购买同样先验证、克隆、保存，再提交。保存失败不会扣钱或提升等级。
6. 第一阶段在船坞/结算/购买时保存，不实现中途续局；退出或崩溃会丢失未结算货舱。存档文件独立于钓鱼的 PlayerPrefs。
7. 经济先限定为受检 int 范围，与既有升级规则相容，溢出必须拒绝事务。正式长线版本升级为统一钱包/价格适配层与大数类型，不通过 float 或静默截断模拟无限增长。
8. 战斗按最多 1/60 秒子步推进；对子弹做线段与圆的扫掠，避免只检测终点。每渲染帧限制追帧次数，多余战斗时间丢弃；燃料按真实经过的帧时间扣除。策略必须在文档和验证中保持一致。

## 尚未实现的正式系统与优先级

| 阶段 | 应补系统 | 推荐实现及原因 | 验收 |
| --- | --- | --- | --- |
| P1：增长内容 | 星域/矿物/敌型、稳定内容 ID、区域门槛 | SO 定义 + C# 解锁规则；复用升级条件 | 不改代码能增加一种资源和一区域；未知 ID 可诊断 |
| P1：经济正式化 | 多资源钱包、原子交易、统一大数、价格服务 | 纯 C# 值对象/账本，调整 UpgradeTree 的钱包适配接口 | 购买、出售、结算、存档往返相同；溢出和失败不部分提交 |
| P1：属性 | 基础 + 永久 + 装备 + 天赋 + Buff | 按来源汇总、规定加乘顺序、变更时缓存 | 移除来源可还原；HUD 与伤害使用同一快照 |
| P2：成长广度 | 专业工具、装备、任务、图鉴、自动化 | 独立领域模块；助手复用采集/命中规则 | 自动化不绕过容量、消耗或结算 |
| P2：存档 | 迁移链、槽位、续局、导出恢复 | 版本 DTO + 迁移函数 + 原子快照 | 历史样本可迁移；未知未来版本不被覆盖 |
| P2：性能 | Jobs/Burst、批量状态效果、渲染剔除/上传 | 只处理测到的热路径；可替换 Combat 模块 | 目标设备 Player 性能报告和密集场景回归 |
| P3：长期 | 重置成长/声望、可选离线产出 | 普通 C# 聚合公式，离线时间封顶并定义时钟回拨规则 | 重复加载不重复领取；不逐帧模拟离线敌群 |
| 发布前 | 设置、输入重绑定、音频、辅助功能、本地化、构建与内容校验 | 沿用项目服务，建立自动化回归和构建检查 | 干净机器构建可运行，存档升级有样本覆盖 |

离线收益、Prestige 和 ECS 全面化都不是第一阶段默认前提。先验证“下一轮确实更高效且有新目标”，再扩张内容。

## 钓鱼原型值得保留和改进的地方

保留：Session 与视图分离、未结算收益和永久金币分开、主动/耗能结束共用结算、稳定升级 ID、共享自动助手规则。新项目直接复用 UpgradeTree，而不继承 FishingGame，也不复制钓鱼固定 4 个目标槽和 3 个助手上限作为通用框架。

改进：钓鱼进度仍为单 int 金币且加载截到一亿；没有通用版本备份服务；物种未提供长期稳定 ID；控制器同时协调输入、模拟和视图；没有容量、多资源和离线。这些是扩展边界，不能仅凭已有 Demo 就报告已完成正式系统。本阶段新增的事务和独立存档先在星际系统验证，不顺手修改钓鱼玩法。

## 依据与验证原则

- 本地逆向主报告：`G:/SteamLibrary/steamapps/common/Groove Core Demo/ReverseEngineering/README_中文.md`。详细静态证据与未知项见本目录 `ReverseEngineeringNotes.md`。
- [Shelldiver 官方页面](https://store.steampowered.com/app/3862670/Shelldiver/)：采集、出售、资源拆解、升级和环境推进。
- [Unity Entities：Archetype](https://docs.unity3d.com/Packages/com.unity.entities@6.6/manual/concepts-archetypes.html) 与项目已解析的 6.6.0 包源码：数据组合与批处理边界。
- [Graphics.RenderMeshInstanced](https://docs.unity3d.com/ScriptReference/Graphics.RenderMeshInstanced.html)：实例绘制的 API 和批次限制；一个类别也可能多批提交，不能承诺一个 Draw Call。

领域验证覆盖消耗/满仓/零血/结算幂等/购买/失败回滚/存档恢复；战斗验证覆盖移动/分离/扫掠最近命中/重复命中/上限/清理。Unity CLI 在实际编辑器中生成资源、编译、执行规则验证及 Play Mode 冒烟，再截图查看。验证结果另记 `TestCode/Verification.md`，未执行的测试不能写为通过。
