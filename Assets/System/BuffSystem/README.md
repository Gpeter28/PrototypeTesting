# Buff 系统

命名空间：`Peter28.System.BuffSystem`。

## 运行演示

打开 `TestCode/Demo/BuffSystemDemo.unity`，进入 Play 模式。

- A / B 中毒按钮：同来源叠到 3 层，不同来源各有实例。
- Increase attack：注册攻击力百分比加成。
- Flame：同一个 Buff 组合攻击力加成和每秒范围伤害；附近敌人受到伤害。
- Dispel source A：只移除 A 的所有 Buff。
- Reset：清除效果并恢复演示血量。

演示参数保存在 `TestCode/Demo` 的 ScriptableObject 资源中。`DemoSettings.asset` 配置基础血量、攻击力和演示 Buff 引用。演示对象的队伍和位置为场景实例信息。

若演示资源尚未生成，运行菜单 `Tools > Peter28 > Buff System > Create Demo Assets And Scene`。已有演示目录时不会覆盖用户修改。

## 配置

通过 Assets/Create/Peter28/Buff System 创建 Buff 和效果配置。

`BuffDefinition` 配置 BuffId、Duration、StackMode、MaxStacks、RefreshDuration、OverflowMode、Effects。BuffId 必须唯一，同一持有者不接受两个不同配置使用同一 ID。持续时间必须有限且大于零，第一版不提供永久 Buff。

效果配置可独立复用，也可拖入同一个 Buff 的 Effects 数组组合。运行时会复制效果参数及堆叠规则；修改 SO 不会改变已存在实例的这些参数。

| StackMode | 行为 |
| --- | --- |
| RefreshOnly | 同来源一个实例，始终一层，重复施加按 RefreshDuration 决定是否续期 |
| Stack | 同来源一个实例，增加层数，共用持续时间和周期节奏 |
| Independent | 同来源每次创建独立实例，各自计时；MaxStacks 限制实例数 |

所有上限均按 `(BuffId, Source.Id)` 分组，不同来源不争抢上限。满层 Reject 拒绝；Refresh 按 RefreshDuration 决定是否续期；ReplaceEarliest 只适用于 Independent，替换最早到期的实例。时间相同按创建顺序选择。独立模式满层 Refresh 刷新最早到期实例。

## 接入角色

角色挂载一个 `BuffComponent`，实现所需服务接口：

- `IDamageReceiver`：生命状态和伤害结算。目标死亡时由伤害系统调用 `Clear()`；组件拒绝向已死亡的伤害接收者添加 Buff。
- `IAttributeModifierReceiver`：注册、更新、注销属性修改项。句柄由属性系统返回，每个效果独立持有。
- `IAreaDamageQuery`：提供范围目标筛选。效果以持有者当前位置为中心，并对查询结果按接收者去重。阵营、敌我关系由查询实现决定。

组件 Awake 自动寻找同物体上的服务；也可在添加 Buff 前调用 `Bind` 注入。运行时不依赖 TestCode 中的演示属性/血量实现。

```csharp
BuffSource source = new BuffSource(attackerEntityId, attackerObject);
BuffInstance instance = targetBuffs.Apply(poisonDefinition, source);
targetBuffs.RemoveBySource(attackerEntityId);
```

Source.Id 由实体系统分配，应在实体生命周期之间避免复用；Actor 是可选引用，销毁后仍保留数值来源 ID。InstanceId 在对应 BuffComponent 内唯一，跨目标记录时同时保存目标身份。

`Apply` 正常返回创建或刷新后的实例；满层拒绝、目标禁用或死亡返回 null。效果回调中调用 Apply 会排队，并立即返回 null；回调处理完成后可用 GetInstances 查询。实例管理 API 只在 Unity 主线程使用。

`GetInstances()` 返回活跃实例快照，外部不能修改其层数、到期时间。`Remove` 可重复调用，只有首次有效；`Clear` 和 `RemoveBySource` 对调用时的活跃实例快照操作。移除立即标记失效，效果清理在当前回调结束后执行，后续 DOT 不会继续触发。

## 时间与生命周期

默认 Update 使用 Time.deltaTime（随 timeScale 暂停）。自动更新关闭后可以手动调用 `Advance(double deltaTime)`，便于战斗时钟和确定性测试。不要同时使用两种时钟，也不要从效果回调递归 Advance。

周期事件在同一组件内按触发时间处理，相同时按实例创建顺序及效果配置顺序处理。卡顿时补算有效期内的全部周期伤害。恰好到期时先执行周期效果再移除；周期和到期相差不超过 1 微秒时对齐，避免 float 配置造成末次 DOT 丢失。

默认第一次 DOT 在一个间隔之后。Immediate 配置将首个事件放在添加时刻，在下一次调度时执行；需要立即结算时，外部在 Apply 后调用 Advance(0)。续期从当前逻辑时间开始，不重置 DOT 节奏。到期只撤销持续效果，不撤回已经造成的伤害。

禁用或销毁持有者会清空效果，不会在重新启用时恢复。配置错误在注册前抛出异常；效果添加失败会撤销已注册贡献；Tick、移除及队列回调错误会记录 Unity 异常，失败 Tick 所在 Buff 被移除。

当前实现以清晰可测为目标，每次周期事件扫描活跃效果。大量目标、高频 DOT 或极长时间补算应先性能分析，再接入全局时间堆；目前没有网络同步、存档、对象池或跨来源合并规则。

## 新增效果

新建 BuffEffectDefinition 子类保存全部可编辑参数，Validate 检查参数，CreateRuntime 创建每个实例独立的 BuffEffectRuntime。按需要实现 OnApply、OnStackChanged、Tick、OnRemove；周期效果必须推进 NextTick，非周期效果保持正无穷。

OnStackChanged 更新已有贡献，不重复注册。OnRemove 要能处理初始化中断，包括尚未成功注册的情况；不要把运行时数据写回 SO。若持有事件订阅、属性句柄或临时对象，在 OnRemove 中释放。

DOT 通过 DamageRequest 向持有者结算；AOE 对查询结果结算，不会自动为范围目标创建子 Buff。光环进出范围时添加、移除子 Buff，需要另写 AuraEffect。

演示攻击力公式为 `(BaseAttack + 固定加成之和) × (1 + 百分比加成之和)`，正式项目可在属性服务中使用自己的公式。

## 验证

菜单 `Tools > Peter28 > Buff System > Verify`，或调用 `VerifyBuffSystem.Main()`。

覆盖 DOT 次数、卡顿补算、来源隔离、上限、刷新时间、独立实例替换和到期、回调驱散与追加、属性撤销、AOE 范围/阵营/去重、组合效果、配置隔离、死亡及非法参数。可在 Edit 和 Play 模式运行；Edit 模式显式清理模拟禁用，Play 模式验证真实 OnDisable 生命周期。

测试创建临时 SO 与对象，结束时清理，不修改演示资源。所有 UnityEditor 依赖仅位于 TestCode/Editor。
