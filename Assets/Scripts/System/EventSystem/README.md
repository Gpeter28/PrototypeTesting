# EventSystem：强类型事件 + 可选 Owner

主版本采用一个业务事件一个 `readonly struct`，通过事件类型分发。所有脚本使用命名空间 `Peter28.System.EventSystem`。

## 目录

- `Runtime/`：主版本 `EventSystem`、`IEventSystem`、`EventListener` 和共用句柄 `EventSubscription`。
- `TestCode/`：主版本事件结构体、伤害/UI 演示及场景。
- `TestCode/Editor/`：场景入口和验证工具。
- `departed/Runtime/`：保留直接传参版，类型使用 `Departed` 后缀。
- `departed/TestCode/`：直接传参版的独立测试场景和工具。
- `Old/Runtime/`：`EventSystemOld`、`IEventSystemOld`，使用 `Delegate[]`，不使用 EventListener，也不支持 owner。
- `Old/TestCode/Editor/`：最简 Old 版本验证工具。

主版本使用正常名称；另外保留的最简实现使用 Old 后缀。`EventSubscription` 由三版共用。

## 主版本接口

```csharp
EventSubscription Subscribe<TEvent>(Action<TEvent> handler, object owner = null);
void Publish<TEvent>(TEvent eventData);
void Unregister<TEvent>(object owner);
void UnregisterAll(object owner);
```

不传 owner：

```csharp
EventSubscription subscription = events.Subscribe<HealthChangedEvent>(OnHealthChanged);
events.Publish(new HealthChangedEvent(100, 80));
subscription.Dispose();
```

传入 owner：

```csharp
events.Subscribe<HealthChangedEvent>(OnHealthChanged, this);
events.Subscribe<PanelStateChangedEvent>(OnPanelChanged, this);
events.Unregister<HealthChangedEvent>(this);
events.UnregisterAll(this);
```

- `owner` 默认是 null，不影响事件分发，也不会被传给回调。
- 非 null owner 仅用于订阅归属，按引用身份比较。
- `Unregister<TEvent>(owner)` 清理该对象对这一事件类型的全部订阅。
- `UnregisterAll(owner)` 清理该对象对所有事件类型的全部订阅，包括重复注册。
- null owner 的订阅互不归组，使用句柄单独释放。批量注销传 null 会抛出 ArgumentNullException，避免误删其他无 owner 订阅。
- 对象不会自动注销；通常在 OnDisable 或 OnDestroy 清理。主场景 HUD 演示 owner 管理，事件日志演示默认 null + 句柄管理。
- 系统 Dispose 后，旧句柄和非 null owner 清理仍可安全调用。

## EventListener 和 EventRoute

`EventListener` 是一条订阅记录：唯一 ID、回调和 owner。唯一 ID 用于精确取消某次注册，owner 用于批量取消。它是内部类型，业务层不需要操作它。

主版本直接使用 `Dictionary<Type, EventListener[]>`，不需要 EventRoute。`departed` 内的 `EventRouteDeparted` 负责字符串事件 ID 的参数签名和监听列表，仅直接传参版使用。

## 派发约定

- 在 Unity 主线程创建和使用实例；Subscribe/Publish 检查所属线程及销毁状态。
- 同步执行，按准确的泛型事件类型分发，不向基类或接口广播。
- 当前发布使用监听快照，回调中增删订阅和按 owner 注销不改变本轮快照。
- 嵌套 Publish 立即执行，使用最新订阅关系。
- 单个回调异常会记录事件类型并隔离，其他监听者继续执行。
- 重复注册独立触发，每个句柄只释放对应注册。
- 业务状态先更新再发布；新订阅者自行读取当前状态，总线不重放历史事件。
- 使用只读结构体并不要求堆分配。正常 Publish 不复制监听数组，不使用 DynamicInvoke；不要在事件中装入庞大的值数据。

## Unity 测试

停止播放后：

- `Tools > Event System > Play Typed Demo`：主版本。
- `Tools > Event System > Play Departed Demo`：直接传参保留版。
- `Tools > Event System > Verify Old Delegate Version`：验证最简 Old 版本，无需进入 Play 模式。
- `Tools > Event System > Clear Demo Play Override`：清除固定演示启动场景。

主场景：`Assets/Scenes/EventSystemDemo.unity`。
保留场景：`Assets/Scenes/EventSystemDemoDeparted.unity`。

两版均可点击伤害、治疗、面板开关、暂停或恢复 HUD。伤害监听器可以同步治疗；界面显示当前业务血量，因此嵌套派发返回后仍显示治疗后的值。

实际游戏中的订阅示例见[星际打捞会话](../../../System/SpaceIncremental/Runtime/Domain/SpaceSession.cs)和[机库 HUD](../../../System/SpaceIncremental/Runtime/SpaceHud.cs)。HUD 禁用时释放会话和按钮订阅，重新启用后根据当前 UI Toolkit 视图树绑定并同步最新状态。可在 Play 模式通过 `Tools > Peter28 > Space Incremental > Verify integration in Play Mode` 复验禁用后的点击、重新绑定和出航事件。守城与钓鱼场景通过 Unity 的 `UnityEngine.EventSystems.EventSystem` 处理指针输入。

在对应场景的 Play 模式执行：

```powershell
unity command eval 'return Peter28.System.EventSystem.VerifyEventSystem.Main();' --project-path G:/src/Unity6/PrototypeTesting --result-only
unity command eval 'return Peter28.System.EventSystem.VerifyEventSystemDeparted.Main();' --project-path G:/src/Unity6/PrototypeTesting --result-only
unity command eval 'return Peter28.System.EventSystem.VerifyEventSystemOld.Main();' --project-path G:/src/Unity6/PrototypeTesting --result-only
```

## 保留版直接传参

实例类型是 `EventSystemDeparted`，接口是 `IEventSystemDeparted`。支持字符串 ID + 无参/1～3 个参数，保留参数签名检查和 owner 清理。

```csharp
IEventSystemDeparted events = new EventSystemDeparted();
events.Register<int, int>(EventIdDeparted.HealthChanged, OnHealthChanged, this);
events.Send(EventIdDeparted.HealthChanged, 100, 80);
events.UnregisterAll(this);
```

与 Unity UI 的同名类型一起使用时，可使用别名：`using GameEventSystem = Peter28.System.EventSystem.EventSystem;`。

## Old 最简强类型版本

`EventSystemOld` 内部为 `Dictionary<Type, Delegate[]>`。每次订阅创建独立包装委托，使相同回调的重复订阅可以分别取消。发布采用快照，不使用 EventListener、EventRoute 或 owner；通过返回的 EventSubscription.Dispose 释放。

```csharp
IEventSystemOld events = new EventSystemOld();
EventSubscription subscription = events.Subscribe<HealthChangedEvent>(OnHealthChanged);
events.Publish(new HealthChangedEvent(100, 80));
subscription.Dispose();
```

三版区别：主版本是强类型事件 + 可选 owner；Old 是强类型事件 + Delegate[]；departed 是字符串 ID + 直接参数。

历次验证结果见[项目操作记录](../../../../PROJECT_LOG.md)。
