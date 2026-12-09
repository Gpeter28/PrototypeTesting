# 区域引导教程

每一步声明玩家可以执行的操作，以及这些操作对应的可点击区域。区域外覆盖半透明遮罩。不同原型可以沿用自己的提示面板、字体和 HUD。

## 接入新原型

1. 在场景中的引导控制器对象上添加 `TutorialGuide`。用 `Configure` 传入该原型专用的 PlayerPrefs 键，以及按顺序排列的 `TutorialStep`。
2. 给每个目标一个稳定的操作名。uGUI 按钮用 `TutorialTarget.ForRect`，UI Toolkit 按钮用 `TutorialTarget.ForElement`，并通过 `GuardPanel` 注册面板根元素。世界空间目标用返回屏幕矩形的函数，单位为像素，原点在左下角。目标随布局、分辨率或镜头改变时，函数应返回当前的区域。只有快捷键的操作使用 `new TutorialTarget("操作名")`。
3. 用 `SetPersistentTargets` 注册「跳过教程」等每步都可用的目标。订阅 `Changed`，通过 `IsActive` 和从零开始的 `StepIndex` 更新提示文字。
4. 在玩家第一次可以操作时调用 `BeginIfNew()`。在快捷键、手柄与按钮回调的操作入口检查 `AllowsAction`。自行轮询鼠标或触摸时，还要用同一个操作名和屏幕坐标检查 `AllowsPointer`。
5. 目标操作成功后调用 `Advance()`。例如，走到码头或钓起鱼后才推进，单纯点击提示不会跳步。最后一步完成和 `Skip()` 都会记录已看过；`Begin()` 可以手动重看，`Cancel()` 用于终止当前流程，保留原有记录。

## 验证

退出 Play 后，从 Unity 菜单选择 `Tools > Peter28 > Tutorial > Verify Guide Rules`。检查覆盖动态区域、步骤之间的权限、常驻出口、首次进入、完成、取消和重看。检查使用临时偏好键。

两个已接入的游戏也提供 Play 模式检查。

- 打开[石誓城场景](../../Scenes/FissionDemo.unity)，在出城前运行 `Tools > Swarm Demo > Verify Tutorial Input`。
- 打开[潮汐钓场场景](../../Scripts/Games/Prototype/FishingDemo/TestCode/FishingDemo.unity)，在小镇运行 `Tools > Peter28 > Fishing > 验证首次出海教程（Play）`。
