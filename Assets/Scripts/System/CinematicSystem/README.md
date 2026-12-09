# 演出流程表与按秒时间轴

系统路径：`Assets/Scripts/System/CinematicSystem`。命名空间：`Peter28.System.CinematicSystem`。

本版编辑角色与镜头的世界位置、旋转，暂不包含 Animator 动作轨、镜头参数轨、音效轨或 Unity Timeline/PlayableDirector 的编辑集成。

## 策划主界面：演出流程表

菜单 **Peter28 → Cinematic → Cinematic Board** 打开（原 Timeline Editor 入口仍可使用）。Editor 和 Runtime 使用同一套流程表与编辑功能。

也可选中挂载 `CinematicDirector` 或 `CinematicRuntimeEditor` 的场景对象，在 Inspector 的 Script 字段下点击 **打开策划演出编辑器**。窗口自动绑定该组件对应的 Director，无需进入 Play；可以直接操作流程表、预览、场景摆位、录制与保存。未指定 Sequence 时可在打开的窗口中指定；RuntimeEditor 必须先指定 Director。

- 横向按角色、镜头分列，纵向按开始秒数排列。第一行展示 0 秒位置和角度，最后一行展示结束姿态。
- 每段显示起止秒数、持续时间、起止位置、起止角度和插值方式，并区分「移动」「转向」「移动 + 转向」「保持姿态」。位置为世界坐标，角度为欧拉角，均按 X/Y/Z 排列。
- 同时开始的演出并列显示。比如角色在 2 秒开始下一段、镜头仍处于 0–4 秒段，镜头列在 2 秒行标注「继续执行 0–4 秒」，不会将原镜头段拆成新关键帧。
- 点击演出段，展开「分段编辑」，可直接输入起点秒、终点秒和两个端点的位置/角度，然后点击「应用此段修改」。应用时预览跳到终点；修改端点会同步影响共用该端点的相邻段。
- 「场景查看起点/终点」定位已记录的端点，随后可在场景手柄或底部坐标中摆位，再用「记录当前姿态」更新。表格与 Timeline 随数据变化同步刷新。
- 改时不允许越过、重合相邻关键帧，也不允许超过总时长；非法输入不会写入部分数据。Editor 应用修改支持 Undo/Redo，Runtime 编辑仍使用独立副本。
- 自动保持段没有两个独立关键帧，点击后可定位到所需秒数并录制新关键帧来拆段。无关键帧的轨道显示「暂无演出」。
- 图表可上下/左右滚动，整个面板也可上下滚动以访问下方编辑区。「简约 Timeline」默认收起，展开后保留原菱形拖动等精调功能。

流程表是现有关键帧数据的实时视图，无需迁移旧 Sequence。旋转沿用现有四元数最短路径插值，不表示按欧拉角圈数旋转；例如 0° 和 360° 会显示为保持姿态。

### 对齐技能命中帧

在 Unity 编辑器的 Cinematic Board 展开「技能命中帧对齐」，拖入技能资源，输入它在本段演出里的起招秒数，再点「选择命中帧并定位」。例如，30 FPS 的技能从演出 1 秒开始，第 6 帧的命中对应演出 1.2 秒。窗口会直接采样该时刻的角色和镜头位姿，保留命中时间的精度。超出演出时长的标记在菜单里显示为灰色。

这项操作只用于编排和预览，不会释放技能或造成伤害。点击「恢复场景」或关闭窗口可还原预览前的位姿；需要保留调整时，用原有的「记录当前姿态」写入演出资源。编辑模式菜单 `Peter28 > Cinematic > Verify Skill Hit Alignment` 可复验时间换算、位姿采样与还原。

## 编辑模式使用

1. 打开 `TestCode/CinematicDemo.unity`。
2. 菜单 **Peter28 → Cinematic → Timeline Editor**，点击「使用场景中的 Director」。窗口可停靠到 Unity 布局中。
3. 点击轨道名称选择角色/摄像机。拖动上方滑条、秒刻度或轨道空白处，或者直接输入「秒」，跳到某个时刻。
4. 在 Scene 视图用 **W 移动 / E 旋转**手柄摆位；也可编辑窗口底部的世界位置、旋转。暂停时不会每帧覆盖手动调整。
5. 点击 **记录当前姿态 K**，将选中对象当前姿态写入当前秒。在 Scene 视图中也可按 K。相同时间的记录会替换原关键帧。
6. 拖动菱形关键帧调整时间；松开时写入，新时间有关键帧则替换。拖动经过的其他帧不会被删除。点击「删除关键帧」删除选中帧，未选择菱形时删除当前时间的帧。
7. 点击「播放」连续预览；再次点击暂停。点击「恢复场景」还原所有参与对象和暂停的控制组件。
8. 点击 **保存** 写入 Sequence 资源。录制、删除、改时、改时长、增删轨道支持 Unity Undo/Redo。

刻度以秒显示，默认 0.1 秒吸附；设为 1 即整秒，设为 0 可自由定位。总时长不能短于最后一个关键帧。线性位置插值、四元数旋转插值；每条轨道可勾选「平滑插值」。第一个关键帧之前和最后一个关键帧之后保持端点姿态。

## Runtime 使用

在示例场景点击 Play，Game 视图底部会出现同样的演出流程表，简约时间轴默认收起。

- 选轨道 → 跳到某秒 → 修改世界位置/旋转 → 记录当前姿态。
- 可以播放、暂停、拖秒数、拖关键帧、增加已有绑定的轨道及删除轨道。
- 在 Unity 的 Play 模式中，还可打开上述编辑器窗口，继续使用 Scene 手柄。
- 独立运行的游戏内通过坐标输入摆位；本版没有独立游戏内的三维拖拽手柄。
- Runtime 使用 Sequence 的独立副本。点击运行时面板的「保存」将副本写入 `Application.persistentDataPath/performance-sequence.json`；完整路径显示在面板中。「重新载入」读取该文件。
- **退出 Play 前务必保存需要保留的修改。** 未保存的工作副本会随 Play 会话结束销毁。
- 可在编辑器窗口点击「重新载入」选择 Runtime JSON，再点击「保存」写入原 Sequence；或在 Play 中点击编辑器窗口的「保存」，直接把工作副本写回源资源。

## 接入自己的场景

1. 创建 `Create → Peter28 → Cinematic → Sequence` 资源。
2. 场景添加 CinematicDirector，指定 Sequence。
3. 在 Bindings 中配置 ID 和 Transform，例如 `hero`、`npc`、`camera`。每条轨道按 ID 查找对象；一个 Transform 只能被一条轨道驱动。
4. 在 SuspendDuringPreview 中指定会竞争 Transform 的移动脚本、Animator、CameraDirector、跟随镜头脚本等。预览结束后恢复原启用状态。物理动态刚体应由接入方切换为合适的演出驱动方式。
5. 打开编辑窗口，点击「添加绑定轨道」逐条添加已绑定对象，会自动记录其 0 秒姿态。
6. Runtime 使用 UIDocument + CinematicRuntimeEditor，指定 Director、Runtime/UI/CinematicEditor.uss 和 PanelSettings；可参考 TestCode/CinematicPanel.asset。示例的中文 TextCore 字体依赖现有 `Assets/SwarmDemo/Art/DemoChinese.ttf`，示例场景复用 DialogueSystem/TestCode 的材质。

预览是临时控制：停止、禁用 Director、关闭编辑窗口、脚本重载、退出 Play 都会恢复预览前的场景姿态。保存 Unity 场景前也会先还原，避免将某一秒的演出姿态写成场景初始状态。保存后如需继续编辑，重新定位时间即可。轨道使用世界坐标；父子对象同时存在轨道时先采样父对象再采样子对象。

## 接回对话系统

1. 将 CinematicDirector 加到 DialogueSetup.Performances。
2. 设置 Director.PerformanceId（默认 `performance`）。
3. 创建 `Peter28 → Dialogue → Actions → Play Timeline`，填入相同 ID。
4. 将该指令放入 Cinematic 对话节点的 Actions。

对话会等待整个时间轴结束；完成/取消后恢复时间轴接管前的位姿。开始对话前先退出编辑预览，避免两个使用者同时接管。同一摄像机不可同时执行时间轴与旧 MoveCameraAction/CameraParametersAction。

## API

| API | 用途 |
| --- | --- |
| CinematicSequence.Duration / Tracks | 持久化的秒时长和轨道数据 |
| CinematicDirector.EditableSequence | 编辑模式源数据 / Runtime 独立工作副本 |
| BeginPreview / Seek(seconds) / Play / Pause / EndPreview | 保存原位、绝对时间采样、播放控制、恢复 |
| SetTargetPose / RecordKey | 摆位及录制当前时间 |
| TimeSeconds / IsPreviewing / IsPlaying / Changed | 状态和变化通知 |
| PoseTrack.Evaluate / Record / MoveKey / FindKey | 确定性采样和关键帧编辑 |
| CinematicStorage.Save / Load | JSON 导出/验证后导入 |
| CinematicSegment.Build / Apply | 生成分段视图 / 验证后原子修改两个共享端点 |

运行时由 Director.Update 自动推进；编辑模式由编辑器窗口推进。外部系统若自行 Tick，不应再重复驱动同一播放实例。

## 验证

编辑模式和 Play 模式都可运行：

```powershell
unity command eval 'return Peter28.System.CinematicSystem.VerifyCinematicSystem.Run();' --format json
unity command eval 'return Peter28.System.CinematicSystem.VerifyCinematicFlow.Run();' --format json
```

覆盖任意顺序 Seek、位置/旋转插值、父子关系、录制/替换/改时/删除、暂停、恢复、JSON 无效输入保护、Runtime 源数据隔离以及对话桥接。

流程表测试覆盖并行段不被拆分、前后保持段、无关键帧轨道、移动/旋转分类、共用端点同步、修改后播放采样、Undo 回调时序，以及无效/过期编辑不破坏原数据。
