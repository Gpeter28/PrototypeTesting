# Groove Core Demo 实现参考与迁移边界

本文记录本机已有静态分析材料支持的结论，以及适配星际战机增量游戏时可以采用的设计。它是项目研究记录，不是恢复的原作者源码，也不是对游戏全部运行行为的完整验证。

分析日期：2026-10-23。参考目录：`G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering`。输入游戏配置版本为 `0.6.28`，引擎为 UE 5.8。研究过程中只读取该目录，没有修改原游戏、导入原游戏美术资源或复制反编译代码进本项目。

## 阅读范围与证据层级

原目录的有用阅读入口为 `README_中文.md`、`readable/`、`evidence/`、`extracted_pak/BShooter/Config/` 与按函数地址定位的 `decompiled/`。

| 目录 | 文件数量 | 字节数 | 作用 |
| --- | ---: | ---: | --- |
| `readable` | 32 | 179359 | 3 份教学伪代码、1 份命名表、28 份核心反编译 C |
| `decompiled` | 715 | 1550362 | 690 个唯一地址的反编译输出，包含游戏函数、引擎包装、辅助代码与重复命名导出 |
| `evidence` | 41 | 72108130 | 字符串与地址、反射候选、资源字符串、导出/验证结果及日志 |
| `assets_legacy` | 5524 | 584367839 | 转换后的 Cooked 资产，不能当成可编辑的完整原项目 |
| `extracted_pak` | 9 | 811559 | 工程描述、7 份项目配置与资产注册表 |
| `GrooveCore_UE58.rep` | 9 | 1172866155 | Ghidra 工程数据库 |
| `tools` | 5483 | 1496123501 | 本次分析依赖与工具，不是游戏实现内容 |

已完整阅读原 README、`readable` 全部 32 份文件（含 28 份核心反编译 C）、函数命名对照表、导出与验证摘要、工程描述和 7 份配置，并对波次、商店、职业成长、经验和保存的相关反射索引进行了检索。逐文件阅读清单见文末。`decompiled` 依据报告中的调用链与玩法类型定位阅读，不承诺 690 个唯一地址及其引擎包装都已经人工完整验证。

本记录区分三种证据：

1. **机器码对应的反编译与配置确认**：能看到实际控制流、循环、字段读取、调用或明确配置值，置信度最高；反编译器恢复的类型和函数签名仍可能不完整。
2. **反射名称、字段与资源交叉印证**：确认接口、状态枚举、数据字段和资源存在，可以判断模块划分；不能单凭名字宣称精确的运行顺序、算法或实际可玩范围。
3. **迁移建议**：本项目为满足增量玩法目标提出的设计，不冒充原游戏机制。

原分析也明确了边界：`G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\README_中文.md:220`。`evidence/validation.json` 的 PASS 验证原 EXE 未变更、导出数量与链接等静态产物，不是性能或整局玩法的运行时测试。

## 最值得借鉴的实现

### 普通敌机：紧凑数据与集中处理

普通敌机的主路径使用 UE Mass Fragment、Tag 与 Processor。已定位的 Fragment 包括变换、移动、生命、状态、节奏动作以及共享表现；死亡和在战斗中状态用 Tag 区分。移动函数先取得连续 Fragment 数组，再按 Chunk 内实体数量更新速度、位置和朝向。

证据：

- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\README_中文.md:54`：Fragment 与 Processor 概述。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\readable\native\EnemyMovement_UpdateChunk.c:44`：取得 Chunk 数据，`:88` 起进入逐实体处理。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\extracted_pak\BShooter\BShooter.uproject:32`：启用 MassGameplay。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\extracted_pak\BShooter\Config\DefaultMass.ini:1`：`ChunkMemorySize=131072`，即 128 KiB 内存块，不能解释成每批 128 架敌机。

收益是减少逐 Actor/组件调度与散乱对象访问。现有证据不能证明所有 Processor 都并行，也不能证明玩家、Boss、场景对象和所有特殊投射物都使用 Mass。

### 表现：按 Mesh 分组，批量上传

Renderer 复用已有数组容量，按共享表现 Fragment 中的 Mesh 键分组。首次遇到 Mesh 才创建对应 Niagara 组件。每组提交位置、朝向、归一化血量、最大血量、延迟血量、闪白时间、显示半径、动作蓄力和状态发光色。上一帧有实体、本帧变零的组仍上传空数据，清除旧显示。

证据：

- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\readable\01_EnemyRendering.pseudo.cpp:19`：完整教学数据流，`:35` 为 Mesh 分组，`:40` 为默认预留容量 1000，`:67` 为归零清理，`:72` 为数组提交。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\readable\native\EnemyRenderer_GatherAndUploadArrays.c:211`：Mass 查询；`:385` 起提交 Niagara 参数与数组。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\evidence\asset_strings.json:1`：Cooked Renderer 和 Niagara 资源的字符串交叉证据。

这样不需要给每架普通敌机单独维护 Mesh 组件和 UI 血条。数组上传仍有转换与复制成本；位置上传函数还建立临时数组，把 24 字节位置转换为 12 字节 Niagara 向量后提交并释放，所以不能宣称整条管线零分配。直接证据是 `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\readable\native\NiagaraArray_UploadPositions.c:71` 和 `:100`。

Draw Call 受材质、Pass、阴影、视图等影响，不能宣称所有敌机只有一个 Draw Call。Niagara 资产出现 GPUComputeScript，也不足以证明全部 AI 或碰撞都在 GPU。

### 空间查询：快照与二维网格

分离入口获取敌机快照，建立实体索引到快照条目的映射，再借助网格内的连续索引、起始位置和数量寻找附近候选。邻域范围根据最大半径和格子尺寸扩大，至少一格，并非无条件固定九宫格。

候选先排除自身，再比较距离平方与半径和平方；真正重叠时才开方并计算修正。完全重叠使用由实体索引产生的稳定角度；还存在场地边缘修正和相对玩家方向的偏置，但权重公式没有完整恢复。

证据：`G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\readable\02_EnemySeparation.pseudo.cpp:7` 为快照，`:20` 为搜索范围，`:34` 为格子遍历，`:45` 为平方距离，`:51` 为完全重叠处理。

在每架敌机平均附近有 k 个候选时，常见成本接近 O(N × k)，优于全场两两查询。极端聚集时仍可退化，不能保证最坏情况线性。入口构造的索引哈希带有临时分配/释放，Unity 迁移可以用可复用缓冲减少这部分成本。对应清理在 `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\readable\native\EnemySeparation_BuildSnapshotAndExecute.c:305`。

二维分离也不等于整个游戏没有物理碰撞、射线或特殊碰撞组件。项目配置确有 Enemy、Player、PlayerBullet、EnemyBullet 的查询碰撞通道，见 `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\extracted_pak\BShooter\Config\DefaultEngine.ini:160`；配置存在不能证明具体对象都走该通道。

### 子弹：集中模拟与独立表现

子弹集中系统累积帧时间，默认间隔约 0.01666 秒；跨过多个间隔时把它们合成一次模拟调用。独立 Renderer 按组提交 BulletPos、BulletVel、BulletId、BulletFeature、颜色、半径和年龄。

证据：

- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\readable\03_BulletScheduling.pseudo.cpp:4`：间隔，`:13`：时间累积，`:23`：一次合并模拟调用。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\readable\native\BulletSystem_TickAccumulatedInterval.c:20`：实际累积循环，`:29`：调用集中模拟。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\readable\native\BulletSystem_SimulateAccumulatedStep.c:1`：入口的签名和浮点参数恢复仍不完整。

集中模拟尾部还能看到待删除索引去重、末尾记录填补空位、更新 ID 映射并缩短连续存储的逻辑；这支持使用紧凑数组和稳定 ID 映射的迁移方向。证据为 `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\readable\native\BulletSystem_SimulateAccumulatedStep.c:337`、`:370`、`:515`、`:529`。不要把可移动的数组下标当作长期实体 ID。

这不是逐子步的固定物理积分。卡顿帧碰撞精度、扫掠补偿、特殊子弹和光束细节仍需分别确认。本项目不应机械复制这种合并大步方式；应明确固定步上限、追帧预算与扫掠碰撞策略。模拟入口存在批量回调调用，但对应引擎辅助函数的完整线程语义未恢复，不能据此承诺全部模拟并行。

### 生成和反馈：排队交给集中系统

敌机生成请求进入原子队列。命中、死亡和入场警告也有集中反馈及 Niagara Data Channel 资源，体现出模拟和表现解耦的方向。

证据：

- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\readable\native\EnemySystem_QueueSpawnRequests.c:80`：队列节点与原子入队操作。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\README_中文.md:164`：命中、死亡与入场提示资产关系。

尚未确认原游戏反馈队列容量、溢出策略和每帧表现预算，不能据此声称特效始终零分配或永不限流。

## 玩法模块：确认了什么，仍不知道什么

### 阶段与整局流程

反射枚举包含 `None / Combat / Upgrading / Transit`，存在波次开始/结束与进入/离开商店接口。商店内部又有 `Inactive / AttributeUpgrade / RelicTrading`，并有结束属性升级和结束遗物交易接口。

证据：`G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\evidence\game_strings.tsv:1511`、`:1538`、`:4571`、`:4632`、`:4641`。

可以推断游戏有战斗、波间升级与交易、转场循环；尚未完整验证每种胜负条件、阶段切换时序、暂停与中途退出的所有边界。

### 波次、敌人与难度

波次字段包含时长的小节数、十六分音符索引、波次难度、每拍额外难度、敌人总血量预算、每小节血量预算和预期掉落预算。生成模块有单位价值、批次价值、按总价值生成、圆形/网格/螺旋/星形编队，以及敌人总数阈值。

证据：

- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\evidence\game_strings.tsv:3029`：波次时长，`:3044`：难度，`:3053`：掉落/生命预算。
- 同文件 `:2205`、`:2225`、`:2237`、`:2245`：按批次/总价值生成；`:2253`、`:2293`、`:2317`、`:2348`：编队相关类型；`:5315`：生成阈值。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\decompiled\144c4e970_GenerateBeatIndexAndTryToSpawnEnemy_UFunction.c:4` 调用 `144c99220`；后者再检查策略并把生成结果交给集中系统。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\decompiled\144c99220_sub_144c99220.c:13`：上述策略检查与提交链。

Cooked DataAsset 目录有 14 份敌人配置、42 份 EnemyLevel 配置、6 个 BattleWorld 与 12 个 RelicPool。资产含 Tutorial、NotInUse、Deprecated，数量不能当成当前实际可玩种类。尚未恢复各世界的完整波表、预算增长曲线、Boss 行为、难度 Mod 的精确叠加公式。

### 伤害、状态和属性

配置明确列出弹道、能量、力量、辅助四个主属性，以及生命、回血、暴击、速度、吸附、幸运和防御等次属性。修改器有加法、乘法、覆盖类型；持续时间范围包含当前编排、波次、节拍和下一次射击前。

证据：

- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\extracted_pak\BShooter\Config\DefaultGame.ini:174`：属性默认配置。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\evidence\game_strings.tsv:965`：属性修改类型；`:3995`：生命周期范围。

配置文案描述腐蚀不衰减、冻结承伤翻倍、燃烧触发后层数减半，以及 4 点防御约减伤 33%、8 点约 50%。这是设计文字证据，不能替代实际伤害公式与状态刷新规则的验证。对应文案在 `DefaultGame.ini:187`。

### 战利品与局内升级

反射类型区分普通经验、忽略预算的经验和职业升级点。存在 LootTable、抽取次数、LootPackage、吸附经验、波末按比例吸附经验，以及当前经验、升级需求、每级增长率、待处理升级次数和波次点数预算。

证据：`G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\evidence\game_strings.tsv:2016`、`:3178`、`:3188`、`:4442`、`:4448`、`:4669`。

`DefaultGame.ini:177` 的局内升级稀有度价值为 4 / 6 / 10 / 12 / 16。`:191` 起按幸运配置稀有度权重，权重不总是相加为 1。尚未确认幸运档位的插值方式、掉落预算扣除时点、拾取失败处理和奖励的幂等保证。

### 武器、遗物与节奏编排

存在 Sequencer 槽位、容量、Relic 位置条件、充能与触发状态，以及武器、被动、玩家输入等触发种类。武器先得到发射协议，再产生集中系统处理的子弹；效果还有自己的执行优先级与运行时修改器。

证据：`G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\evidence\game_strings.tsv:4245`、`:4352`、`:4799`、`:5172`；修改器生命周期见 `:3995`。

这解释了游戏为什么把节奏数据放进敌机和武器系统。当前材料不足以完整还原所有遗物、组合规则、音频量化排程及拖放合法性检查。目标增量原型可以先把节奏触发替换为射速/冷却；只有明确需要音乐玩法时才加入完整 Sequencer。

### 商店、货币和内容经济

MoneySubsystem 提供查询、设置、获得、支付和变化通知。ShopSubsystem 有生成商品、库存、商品变化、已售标志、折扣倍率、刷新锁与每波重置计数。还有保证商品和进入商店最低货币等预设字段。

证据：`G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\evidence\game_strings.tsv:2772`、`:2813`、`:2856`、`:4170`、`:4650`、`:4859`、`:5162`。

`DefaultGame.ini:233` 起为武器遗物基价 12、非武器基价 6、稀有度倍率 1 / 1.75 / 3 / 5.4 / 9 和折扣概率 0.05。尚未确认完整价格公式、售出比例、刷新递增、兴趣收益和交易事务边界。

### 永久成长、内容解锁和保存

Profile 保存版本、职业升级信息、职业资源、角色职业档案、解锁与已查看 ID。Run 保存本局是否有效、当前波次、角色、Sequencer 遗物、难度 Mod ID、星尘与升级状态。RunHistory、Setting、Util 分开，且存在各自加载/创建、保存和记录结束局接口。

证据：

- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\evidence\game_strings.tsv:914`：Run 字段，`:1155`：Profile 字段，`:1625`：各保存类型。
- 同文件 `:2215`、`:2260`、`:2307`：加载、保存和更新波次接口。
- 同文件 `:1303`、`:1671`：职业资源、升级购买与升级树类型。
- `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\extracted_pak\BShooter\Config\DefaultGame.ini:103`：职业升级作为独立资产类型扫描。

这些证明了局内与永久成长分层的意图；尚未恢复文件写入原子性、备份、损坏恢复、版本迁移、离线收益、改时间处理、重置/转生机制和完整中断恢复语义。不能把接口名存在当成这些能力已经验证。

### UI、反馈与资源组织

Cooked 资产目录包含波次 HUD、Sequencer 拖放、商店、属性升级、永久树、结算、设置和教学。UI 通过属性、货币、阶段、库存变化等 Delegate 获取状态。普通敌人血条与飞船表现共用集中数据管线。

项目默认禁用动态 GI、反射、光追和 Nanite，启用 PSO 预缓存；仍保留虚拟阴影和用户设置开关。见 `G:\SteamLibrary\steamapps\common\Groove Core Demo\ReverseEngineering\README_中文.md:174`。默认配置不能直接等同于实际运行值。

## UE 实现向 Unity 的映射

| 原游戏手段 | Unity 中可采用的对应手段 | 本项目使用理由与边界 |
| --- | --- | --- |
| Mass Fragment / Processor | 先集中数据模拟；规模需要时迁移 Jobs/Burst 或 Entities | 普通敌机、子弹、回收物重复度高，适合批处理；钱包、保存、UI 不需要强塞 ECS |
| Shared Fragment 中的 Mesh | 表现类型 ID 与共享 Mesh/Material 配置 | 模拟只依赖稳定 ID，表现按类型分组 |
| Niagara 数组 Mesh 渲染 | 实例化渲染、Entities Graphics，必要时 VFX Graph | 控制 GameObject 数量，血条/闪白可成为实例参数；实际支持取决于当前渲染管线与测量 |
| ArenaGrid 快照 | 二维均匀空间网格与只读帧快照 | 邻域分离、目标获取、子弹候选与吸附查询共用空间结构 |
| Spawn Queue / Tag 变更 | 命令缓冲、延迟增删、稳定实体 ID | 避免遍历时改集合，击杀和回收只结算一次 |
| Attribute + Runtime Modifier | 基础值、永久升级、局内效果、临时状态分层计算 | 修改时重算快照，战斗热路径直接读数值，避免逐弹复杂事件广播 |
| DataAsset / Tag | ScriptableObject 定义、稳定内容 ID 与明确枚举 | 内容与代码分离，支持编辑器验证和保存迁移 |
| ArenaPhase / ShopFlow | 明确的航行/回收/返航/船坞状态机 | 按目标增量循环重新定义阶段，不照抄短局商店循环 |
| Profile / Run / Setting Save | 永久档案、当前出航、设置分层 DTO | 保存不序列化运行时对象引用，升级和奖励通过唯一事务处理 |
| Niagara Data Channel 反馈 | 有上限的表现请求队列与对象池 | 特效、数字、音效可以独立预算，避免表现规模无上限跟随实体数量 |

采用 ECS 的依据应是可测量的更新/查询规模、数据布局与团队维护成本。原游戏的关键优势是数据集中、空间裁剪与批量表现，ECS 名称本身不能替代这三件事。性能目标需要在本项目内建立计数器与 Profiler 基线，不能引用原游戏来保证某数量的帧率。

## 面向星际战机增量游戏的逻辑

下面是本项目的迁移建议，不是原游戏已确认机制，也不把未研究的其他参考游戏当作事实来源。

建议外层循环为：船坞选择配置 → 出航战斗和回收 → 能源/舱容形成取舍 → 主动返航结算 → 永久购买与功能解锁 → 更深区域与自动化。

1. 把短局波次构筑与永久升级分层。局内临时增益随出航结束；永久升级只通过经济服务购买并进入档案。
2. 每次击杀、拾取和返航结算有稳定标识。先记录收获，再通过确定的结算入口入账；加载恢复、死亡和重复回调都不能重复发奖。
3. 区域配置决定资源种类、威胁强度、敌人预算与回收效率。不要直接把敌人数增长等同于增量深度；更高效率、容量、自动化和新区域应提供不同成长目标。
4. 先完成自动射击、敌人生成、扫掠命中、回收、返航、购买和保存的闭环。音乐 Sequencer、大量遗物组合、复杂 Boss 与离线收益作为独立后续系统。
5. 性能验证至少记录敌机、子弹、回收物、候选查询数量、渲染批次和每帧表现请求；密集聚集与卡顿帧属于必要场景。
6. 使用集中模拟时保留数据和表现边界，后续可以替换为 ECS/Burst 后端；不让 UI、档案或内容定义依赖具体实体实现。

关于此前钓鱼系统的复用，应以本仓库实际审计结果为准。本报告只提供迁移契约：鱼/敌机定义、背包/舱容、出售/返航结算、升级购买、任务和保存可共享业务思想；逐对象更新、奖励直接写钱包和 UI 直接改数据的实现应重点检查。

## 核心材料阅读清单

`readable` 的以下 32 个文件已全部完整阅读；大型函数按连续区段读至文件末尾，没有只读摘要便声称完整核对。

| 文件组 | 完整阅读文件 |
| --- | --- |
| 教学与索引 | `01_EnemyRendering.pseudo.cpp`、`02_EnemySeparation.pseudo.cpp`、`03_BulletScheduling.pseudo.cpp`、`function_names.csv` |
| 网格 | `native/ArenaGrid_WorldPositionToCell.c` |
| 子弹 | `native/BulletRenderer_GatherAndUploadArrays.c`、`native/BulletSystem_Construct.c`、`native/BulletSystem_SimulateAccumulatedStep.c`、`native/BulletSystem_TickAccumulatedInterval.c` |
| 移动 | `native/EnemyMovement_ConfigureQueries.c`、`native/EnemyMovement_Execute.c`、`native/EnemyMovement_UpdateChunk.c`、`native/EnemyMovement_UpdateChunkThunk.c` |
| 敌机表现 | `native/EnemyRenderer_Construct.c`、`native/EnemyRenderer_GatherAndUploadArrays.c`、`native/EnemyRenderer_GatherChunkByMesh.c`、`native/EnemyRenderer_TickAndUpload.c` |
| 分离 | `native/EnemySeparation_BuildSnapshotAndExecute.c`、`native/EnemySeparation_ConfigureQueries.c`、`native/EnemySeparation_ResolveChunk.c` |
| 生成 | `native/EnemySystem_QueueSpawnRequests.c` |
| Fragment 反射 | `native/EnemyHealthFragment_GetScriptStruct.c`、`native/EnemyMovementFragment_GetScriptStruct.c`、`native/EnemyPresentationSharedFragment_GetScriptStruct.c`、`native/EnemySequencerHitFragment_GetScriptStruct.c`、`native/EnemyStatusFragment_GetScriptStruct.c`、`native/EnemyTransformFragment_GetScriptStruct.c` |
| 查询与上传 | `native/MassQuery_IterateChunks.c`、`native/NiagaraArray_UploadColors.c`、`native/NiagaraArray_UploadFloats.c`、`native/NiagaraArray_UploadPositions.c`、`native/NiagaraComponent_SetIntParameter.c` |

`EnemyMovement_UpdateChunkThunk` 的导出主体与 `EnemyMovement_UpdateChunk` 相同，已对照完整内容；`EnemyRenderer_TickAndUpload` 的导出包含集中更新目标函数的主体。文件数量不等于相同数量的独立算法。

`decompiled` 额外核对了敌人生成的节奏包装/策略入口、接触玩家、伤害网格、死亡 Processor 及其回调。它们仍保留大量未恢复的 UE 类型、函数和偏移，未确认字段不赋予虚构的精确业务名称。

本研究不包含游戏内帧时间采样、原 UE 项目编译或对全玩法的动态跟踪。项目后续实现与测试记录见同目录的 `Architecture.md` 及实际测试产物。
