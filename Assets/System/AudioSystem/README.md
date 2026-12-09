# AudioSystem

基于 Unity 6 的音频系统原型，命名空间为 `Peter28.System.AudioSystem`。

## 两个抽象类

```text
业务 / MusicDirector / VoiceDirector
                  ↓
             AudioManager
                  ↓
      AudioBackend + AudioVoice（抽象）
                  ↓
      UnityAudioBackend + UnityAudioVoice
                  ↓
         AudioSource / AudioListener
```

- `AudioBackend`：初始化、异步资源加载、资源释放、创建独立播放实例、关闭。
- `AudioVoice`：一次播放的 Play、Pause、Resume、Stop、Seek、音量、位置和释放。
- `AudioManager`：只依赖上述抽象类；不引用 `AudioSource`、`AudioListener`、Wwise 类型。
- Unity 中 `AudioSource` 负责发声，`AudioListener` 负责收音。原生实现会复用场景中已有的有效 Listener；没有时才按配置创建一个。
- 未来接入 Wwise 时实现这两个抽象类。Wwise 的 Bank/Event 依赖放进后端私有资源对象，playingID 放进 Voice，管理层 API 保持一致。本项目尚未实现或验证 Wwise 后端。

## 快速运行

1. 打开 `Assets/System/AudioSystem/TestCode/AudioSystemDemo.unity`。
2. 打开菜单 **Tools > Audio System > Debugger and Demo**。
3. 进入 Play Mode，使用窗口按钮测试同名并发、暂停/恢复、3D 定位、音乐切换、语音冷却和音量。
4. 如果场景不存在，使用窗口中的 **Create / open demo scene** 按钮生成。

示例自动合成测试音，不需要外部音频或 Wwise。场景的 Game View 仅提供摄像机背景，操作入口是编辑器调试窗口；不修改其他系统和原有场景。

## 业务接入

在场景根对象上添加 `UnityAudioBackend` 和 `AudioSystemHost`，把 Host 的 Backend 指向该后端。后端 Inspector 的 Events 每项填写唯一 Id，以及 Clip 或 ResourcesPath（不含扩展名）。也可以在初始化后调用后端的 `Register` / `RegisterResources` 动态注册。

```csharp
using Peter28.System.AudioSystem;

AudioManager audio = host.Manager;
AudioPlaybackHandle handle = audio.Play("battle.hit", new AudioPlayOptions
{
    Channel = AudioChannel.Sfx,
    Owner = this,
    Follow = transform,
    Spatial = true,
    MaxStartDelay = 0.15f,
    DebugName = "Player hit"
}, result =>
{
    if (result.Reason == AudioEndReason.Completed)
    {
        // 只有自然结束才推进需要等待声音播完的业务。
    }
});

audio.SetPaused(handle, true);
audio.Seek(handle, 0.2f);
audio.SetPaused(handle, false);
audio.Stop(handle);
```

Host 每帧用 unscaledDeltaTime 驱动 Manager。独立使用 `new AudioManager(backend)` 时，调用方负责每帧 Tick 和最终 Dispose；一个后端只能交给一个 Manager 管理。所有公共操作和租约释放必须在创建 Manager 的 Unity 主线程执行。

`Owner` 是生命周期归属；`Follow` 是位置来源。两者可以不同。Owner 销毁会停止请求；Follow 销毁后保留最后位置。如果对象只是回池或禁用但没有销毁，业务必须在退出时调用 `StopOwner(owner)`。不使用静态全局单例，也不自动跨场景保活；如需全局音频，由项目启动层管理 Host 的跨场景生命周期。

## 播放状态与回调

```text
Loading → Playing ⇄ Paused → Stopping → 终结
Loading → Cancelled / Failed / Expired / OwnerDestroyed / Shutdown
```

- 逻辑句柄在加载前返回，跨 Manager 实例唯一；同名 Event 的每次请求互不覆盖。
- Loading 时的 Pause、Seek 保存期望状态，加载成功后应用。Loading 时 Stop 立即取消播放意图，迟到资源不会触发播放。
- 结束原因区分 Completed、Stopped、Cancelled、Failed、Expired、OwnerDestroyed、Shutdown。
- 终结先移除实例、释放 Voice 和租约，再排队通知业务。回调在 Tick 尾部或 Dispose 中派发；允许回调重新 Play/Stop/Dispose。回调异常被隔离并记录。
- Stop 可以异步确认。Manager 在 Voice.IsFinished 为 true 前保持资源租约；重复 Stop 不重复释放或通知。
- Dispose 是强制关闭：Voice.Dispose 必须同步停止并脱离后端资源，随后才能释放租约。实现其他后端时必须满足这个契约。
- MaxActiveRequests 限制管理请求总数，超限返回带 Failed 结果的独立句柄，不自动抢占已有声音。

## 资源租约

```csharp
AudioResourceLease preload = audio.Preload("battle.hit");
// 每帧检查 preload.IsReady / preload.Error；在场景准备阶段使用。
// 播放请求会另持自己的租约，预加载提前释放不会影响正在播放的请求。
preload.Dispose();
```

同一 Event 的加载合并成一个 Task。预加载和每次播放各计一份引用；引用归零且加载结束后，经过 ResourceIdleSeconds 才淘汰。失败且无引用时立即淘汰，后续请求可以重试。取消一个等待者不会取消其他等待者的共享加载。预加载租约需要调用方显式释放，重复 Dispose 安全。

Unity 后端支持直接引用 Clip 和真正的 `Resources.LoadAsync<AudioClip>`。其 Release 清除的是系统缓存所有权，不强制调用全局 `Resources.UnloadAsset`：资源可能还被其他系统持有。直接配置的 Clip 也会被目录引用常驻。需要实际回收 Unity 原生资产时，在合适的场景边界由项目统一执行异步的未使用资产回收，或将后端替换为具有显式句柄释放语义的资源系统。当前实现没有字节级内存预算或 LRU 容量上限。

## 音量和暂停

- 有效音量 = 实例音量 × Channel 音量 × Master 音量，全部使用线性 `0～1`。
- 通道：Music / Sfx / Voice / Ambient / UI。可在 Unity 后端为每个通道配置 AudioMixerGroup。
- 当前增益由 Manager 应用到实际 Voice，不依赖 Transform 父子关系传递。
- 实例暂停和通道暂停独立叠加，取消其中一个不会误恢复另一种暂停。
- 不修改全局 AudioListener.volume / pause；Unity Voice 自己负责暂停，并忽略外部 Listener.pause。
- AudioSource 由后端池化并在归还时停止、移除 Clip 和 Mixer 引用；池仅缓存组件，不额外持有音频资源。

## 音乐与语音策略

`AudioMusicDirector.TransitionTo(eventId, fadeSeconds)` 实现 latest-request-wins。旧加载完成不会恢复过期音乐；新音乐加载失败时保留当前音乐；新音乐就绪后用 unscaled 时间交叉淡入淡出。调用顺序为 Manager.Tick 后 Director.Tick；Dispose Director 后再关闭 Manager。

`AudioVoiceDirector.TryPlay(...)` 提供一个前景语音槽：同说话人冷却、优先级、是否可打断、业务 Owner。更高优先级可打断允许打断的当前语音；同级和低级被拒绝。若底层停止需要异步确认，当次抢占请求返回 false，业务可在确认停止后重试，避免两句重叠。冷却从请求接受时计时，失败也消耗本次冷却。拒绝不创建请求，因此不触发结束回调。

这是原型范围内的策略：没有实现多层音乐请求栈、节拍对齐、对白顺序队列、Wwise RTPC/Switch/State、声源聚合、遮挡或虚拟声部。可以在上述边界上扩展，不应把未实现的能力作为已有功能描述。

## 验证

- **Tools > Audio System > Debugger and Demo > Run lifecycle verification**：Edit Mode 下运行替代后端测试，不依赖声卡和外部资源。
- Pipeline 命令 `audio_verify` 运行同一批测试。
- 批处理入口 `Peter28.System.AudioSystem.AudioSystemVerification.RunBatch`：执行生命周期测试、通过 Unity Editor API 生成演示场景和 WAV，再进入 Play Mode 验证原生后端，完成后退出测试编辑器。
- 报告：`TestCode/Results/Verification.txt`。

测试覆盖同名回调、回调重入、预加载引用、共享加载、加载中取消、迟到资源回收、有效期、待播 Pause/Seek、异步 Stop、销毁 Owner、音量合成、失败重试、请求预算、音乐过期请求和失败恢复、语音规则、关闭与回调中关闭；原生 Play Mode 另外检查自然结束、空间坐标、暂停、停止、对象池、真实 Resources 异步链路及音乐调用。

自动验证检查的是程序状态和调用链，不替代人工试听、目标设备性能测试或 Unity Audio Profiler 测量。
