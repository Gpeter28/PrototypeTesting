# 对话系统

命名空间：`Peter28.System.DialogueSystem`。参考 Just4Fun 原来的节点 ID、Next、Choices 分支结构；本版使用可在 Inspector 编辑的 ScriptableObject，不依赖旧项目的单例、StarterAssets 或 DOTween，也不直接读取旧 JSON。

## 立即测试

打开 `Assets/System/DialogueSystem/TestCode/DialogueDemo.unity`，进入 Play。

- WASD 移动蓝色玩家；点击「直接对话」或「演出对话」。
- 字幕在下方；12 个选项出现在右侧、字幕区域上方。W/S、上下键改变选择并自动滚动；鼠标滚轮/拖动可浏览，点击选项或 Enter/Space 确认。
- 演出示例先同时执行角色走位、镜头移动旋转和 FOV 变化，再执行 Animator 动作。
- 「中断 / 恢复」可在演出中取消。两类对话均锁玩家操作，不修改 Time.timeScale。
- 示例 UI 使用 TestCode 内独立的 DialogueChinese SDF 字体图集，源字体引用项目已有 `Assets/SwarmDemo/Art/DemoChinese.ttf`；导出到其他项目时应一起迁移源字体或替换。

## 接入场景

1. 在 Canvas 下放入 `TestCode/DialogueView.prefab`，Canvas 配置 GraphicRaycaster；场景需要一个 EventSystem 和对应 Input Module。
2. 创建 DialogueRunner、DialogueInputLock、DialogueSetup；给 Setup 绑定 Runner、View、InputLock。
3. 将玩家移动、攻击、交互、视角输入脚本放入 InputLock.GameplayBehaviours。**必须由接入方指定要锁定的脚本**，系统不会猜测哪个组件是玩家控制器。不要放入 Animator、Runner 或 UI 输入组件；若已有跟随摄像机控制器，也应在演出时暂停其写入，避免与 CameraDirector 竞争。
4. 摄像机添加 CameraDirector，绑定到 Setup.Camera。演出角色添加 DialogueActor，填写唯一 ActorId、Animator；目标位置添加 DialogueMarker，填写唯一 MarkerId；全部加入 Setup 的数组。
5. 创建 `Create > Peter28 > Dialogue > Dialogue` 资源；填写 StartNode、Nodes。Id 必须唯一，Next/Choices.Next 为空表示结束，否则必须对应现有节点。
6. 调用 `runner.StartDialogue(definition)`。可添加 DialogueKeyboardInput 并绑定 Runner；使用该输入适配器时，将 EventSystem.sendNavigationEvents 设为 false，避免 Input Module 与适配器重复提交。鼠标事件仍然生效。也可自行用 Input Actions / 手柄绑定下面的公共 API，省略键盘适配器。

默认 DialogueActor 的移动为世界坐标 Transform 插值，适合演出走位，不包含寻路、碰撞避让或自动播放行走动画。带 Rigidbody、NavMeshAgent、root motion 的角色应实现 IDialogueActor 接入自己的移动系统，并暂停会竞争 Transform 的控制逻辑。

## 配置演出

Direct 模式只展示文本和选项，不接受 Actions。Cinematic 模式进入节点时展示字幕并按 Actions 顺序执行；完成后才允许继续或选分支。

`Create > Peter28 > Dialogue > Actions` 提供：

| 资源 | 配置与行为 |
| --- | --- |
| Move Actor | ActorId、MarkerId、Duration；移动并旋转到目标 |
| Animate Actor | ActorId、完整 Animator 状态名（如 Base Layer.Greet）、Layer、BlendDuration、Duration |
| Move Camera | MarkerId、Duration；世界坐标移动及旋转，包括俯仰、偏航、滚转 |
| Camera Parameters | FOV、近远裁剪面、正交尺寸/模式、LensShift、Duration |
| Parallel | 同时执行多条叶子指令，等待全部完成；不支持嵌套组 |
| Play Timeline | 通过 PerformanceId 播放 PerformanceSystem 编辑器制作的按秒时间轴；在 DialogueSetup.Performances 绑定 Director |

动画 Duration 是等待时间，不是自动推断片段长度；状态过渡和返回 Idle 由 AnimatorController 配置。动画不会强行回滚到对话前状态。角色停留在演出后的当前位置；取消只停止后续移动。摄像机则在结束/取消时恢复进入对话前的位姿和参数。

同一并行组不要让两个指令同时写同一个角色位置或摄像机同一通道；摄像机位姿与参数两个通道可以并行。零时长代表立即到达。位姿/参数及角色移动使用未缩放时间；Animator 的时间模式由 Animator 自身配置决定。

## 公共接口

| API | 用途 |
| --- | --- |
| DialogueRunner.Configure(view, inputLock, context) | 注入自定义 UI、操作锁、场景绑定；播放期间禁止重配 |
| StartDialogue / Advance / Submit / SelectChoice / MoveChoice / Cancel | 启动、推进、确认、选择、导航、中断 |
| IsPlaying / IsPerforming / CurrentNode / SelectedChoiceIndex | 查询运行状态 |
| Started / NodeChanged / ChoiceSelected / Ended / Failed | 生命周期事件；Ended 参数 true 表示取消 |
| IDialogueView | 替换 UI 实现 |
| IDialogueInputLock.Acquire() | 返回 IDisposable 锁租约，释放时恢复之前的状态 |
| DialogueContext.BindActor / BindMarker / Camera | 按 ID 注入演员、目标点和摄像机服务 |
| IDialogueActor.MoveTo / PlayAnimation | 接入现有角色控制器 |
| DialogueAction.CreatePerformance(context) | 自定义音效、特效、事件等演出指令入口 |
| IDialoguePerformance.Tick(deltaTime) / Dispose() | Tick 返回 true 表示完成；Dispose 停止该实例并释放资源 |

自定义演出状态放在 IDialoguePerformance 实例中，不应写回共享 DialogueAction 资源。Runner 每帧自动 Tick；手动调用 Tick 主要用于测试，不应在运行时额外重复驱动。

## 验证

Editor 测试工具均放在 `TestCode/Editor/`。打开 Demo 并进入 Play 后，通过 Unity CLI 分两步调用：

```powershell
unity command eval 'return Peter28.System.DialogueSystem.VerifyDialogueDemo.Start();' --format json
unity command eval 'return Peter28.System.DialogueSystem.VerifyDialogueDemo.Result();' --format json
```

返回 RUNNING 时稍后再读取，完成返回 PASS 或 FAIL。测试覆盖配置校验、嵌套锁、分支、12 项滚动、镜头与角色并行、动作播放、取消及禁用清理。不要直接向 CLI 返回 Task，因为该桥接版本序列化 Task 时会阻塞编辑器主线程。
