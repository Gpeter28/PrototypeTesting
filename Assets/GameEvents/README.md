# 强类型事件总线 V1

## 位置与范围

- `Runtime/`：可供其他游戏模块使用的 `IEventSystem`、`EventSystem`、`EventSubscription`。
- `Demo/`：独立的单目标伤害与 UI 测试，不替换 SwarmDemo 的现有伤害逻辑。
- `Demo/EventBusDemo.unity`：在 Unity 中打开后进入 Play 模式，用鼠标点击测试。
- `AgentScripts/VerifyEventBus.cs`：通过 Unity CLI 运行的边界与 Play 模式集成检查。

演示界面用 IMGUI 绘制，不依赖 UI 预制体或中文字体。它用于验证通信行为，不是正式游戏 HUD。

## 手动测试

1. 点击 Deal 15 damage：业务生命值和 HUD 同时减少，日志收到伤害和生命值事件。
2. 点击 Heal 10：只发布生命值变化事件，不增加伤害事件计数。
3. 点击 Pause HUD listening，再造成伤害：业务状态与日志继续变化，HUD 保持旧值。
4. 点击 Resume HUD listening：读取当前状态并恢复监听，旧事件不重放。
5. 点击 Open panel / Close panel：面板展示通过独立的 UI 事件更新。
6. 反复暂停、恢复再操作：一次生命值变化只增加一次 HUD 通知。
7. 生命值为零后继续攻击：不发布新的伤害；Restore health 恢复到 100。

## 核心用法

启动入口在 Unity 主线程创建 EventSystem，将 IEventSystem 实例传给业务和监听模块；由启动入口销毁总线。

这里的完整类型名是 `GameEvents.EventSystem`。如果脚本同时引用 `UnityEngine.EventSystems`，使用完整类型名或 `using GameEventSystem = GameEvents.EventSystem;` 别名，避免与 Unity UI 的同名类型产生歧义。

```csharp
private EventSubscription subscription;

private void StartListening(IEventSystem events)
{
    subscription = events.Subscribe<HealthChangedEvent>(OnHealthChanged);
}

private void OnHealthChanged(HealthChangedEvent message)
{
    Debug.Log(message.CurrentHealth);
}

private void StopListening()
{
    subscription?.Dispose();
    subscription = null;
}
```

业务状态更新完成后调用 `events.Publish(new HealthChangedEvent(previous, current))`。
新监听者自行读取当前状态。事件总线没有历史缓存、请求返回值或网络同步功能。

## 分发约定

- 准确类型匹配，以 `Publish<TEvent>` 的泛型类型为准，不向基类或接口广播。
- 主线程同步派发；Publish 返回前完成回调。总线检查调用线程是否与创建线程一致，因此必须在主线程构造。
- 回调按注册顺序遍历，但业务结算不应依赖这个顺序。
- 订阅数组采用写时复制，正常 Publish 不复制订阅数组，也不通过 DynamicInvoke 装箱事件。
- 当前 Publish 使用开始时快照；其中取消的监听者仍完成本轮，新监听者从下一次 Publish 开始生效。
- 嵌套 Publish 立即执行，使用当时最新的订阅关系。避免循环事件链。
- 重复 Subscribe 是独立订阅；每个句柄仅取消对应的一次注册，Dispose 可重复调用。
- 回调异常交给异常处理器，默认输出事件类型和异常；其他监听者继续执行。
- EventSystem.Dispose 清理全部订阅；正在执行的快照会继续完成。之后 Publish 和 Subscribe 抛出 ObjectDisposedException，旧订阅句柄仍可释放。
- MonoBehaviour 通常在 OnEnable 订阅、OnDisable 释放。演示中的 EventDemoHud 展示了初始化、重启和状态同步。

演示伤害事件只有一个目标，因此没有实体 ID。接入正式战斗时，应增加来源、目标、伤害种类等数据，并保留明确的伤害结算入口。

## CLI 验证

在测试场景的 Play 模式运行：

```powershell
unity command run_script --file AgentScripts/VerifyEventBus.cs --entry VerifyEventBus.Main --project-path G:/src/Unity6/PrototypeTesting --format json
```

首次验证结果：PASS，16 项检查。覆盖同步分发、重复订阅、幂等释放、准确类型、异常隔离、线程约束、快照与嵌套发布、总线销毁，以及真实 Play 模式中的伤害/UI 联动。

创建脚本使用 additive 场景并设置 `EditorSceneManager.playModeStartScene` 为演示，以保留已有场景的未保存编辑。当前编辑器的 Play 入口因此指向本演示。
回到原游戏：先停止 Play，然后运行下列命令，清除演示启动覆盖并关闭演示场景；它不会保存或卸载原有场景。

```powershell
unity command run_script --file AgentScripts/CloseEventDemo.cs --entry CloseEventDemo.Main --project-path G:/src/Unity6/PrototypeTesting --format json
```
