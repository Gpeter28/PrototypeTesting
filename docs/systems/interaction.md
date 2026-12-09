# 界面、镜头与叙事

[系统索引](index.md) · [项目架构](../../ARCHITECTURE.md)

## UILayoutSystem

**UI 布局管理**。用 ID 注册 GameObject、Canvas 或 VisualElement。显示、替换、关闭时重算窗口可见性，并按普通、叠加、遮盖或清栈规则处理返回。

[源码入口](../../Assets/System/UILayoutSystem/UILayoutManager.cs) · [验证入口](../../Assets/System/UILayoutSystem/TestCode/Editor/UILayoutChecks.cs) · [模块说明](../../Assets/System/UILayoutSystem/README.md)

## TutorialSystem

**区域引导教程**。原型配置步骤、许可动作与屏幕目标；引导向 uGUI、UI Toolkit 和直接读取输入的脚本提供许可。原型在目标动作完成后推进步骤，每个原型有单独的完成状态。

[源码入口](../../Assets/System/TutorialSystem/TutorialGuide.cs) · [验证入口](../../Assets/System/TutorialSystem/TestCode/Editor/TutorialGuideChecks.cs) · [模块说明](../../Assets/System/TutorialSystem/README.md)

## CameraSystem

**摄像机控制**。摄像机位姿和镜头参数各自过渡，可以取消。调用者可以保存状态快照并在演出结束时恢复。

[源码入口](../../Assets/Scripts/System/CameraSystem/Runtime/CameraDirector.cs) · [验证入口](../../Assets/Scripts/System/CameraSystem/TestCode/Editor/VerifyCameraSystem.cs) · [模块说明](../../Assets/Scripts/System/CameraSystem/README.md)

## DialogueSystem

**分支对话**。根据对话资源显示字幕与选项，选择后进入目标节点。演出动作可调度角色、镜头、动画和 Timeline，通过输入租约锁定与恢复玩法控制。

[源码入口](../../Assets/Scripts/System/DialogueSystem/Runtime/DialogueRunner.cs) · [演示场景](../../Assets/Scripts/System/DialogueSystem/TestCode/DialogueDemo.unity) · [模块说明](../../Assets/Scripts/System/DialogueSystem/README.md)

## CinematicSystem

**演出流程表与时间轴**。流程段落含角色和镜头的位姿轨道。播放按时间采样关键帧并应用到绑定对象；编辑器和运行时支持预览，运行时编辑使用独立副本。

[源码入口](../../Assets/Scripts/System/CinematicSystem/Runtime/CinematicDirector.cs) · [演示场景](../../Assets/Scripts/System/CinematicSystem/TestCode/CinematicDemo.unity) · [模块说明](../../Assets/Scripts/System/CinematicSystem/README.md)

## LoopScrollSystem

**循环滚动与对象池**。演示基于 LoopScrollRect 管理可见格子的租用、回收和重新绑定，支持横纵向列表以及有限或无限索引。界面展示创建数和池占用。

[源码入口](../../Assets/Scripts/System/LoopScrollSystem/TestCode/PooledLoopDemo.cs) · [演示场景](../../Assets/Scenes/UIScene.unity) · [模块说明](../../Assets/Scripts/System/LoopScrollSystem/README.md)
