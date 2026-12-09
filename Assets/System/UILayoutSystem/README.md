# UI 布局管理

`UILayoutManager` 管理同一原型中已注册页面的显示与返回顺序。设计参考 m96 的 `WindowD.gs`（窗口栈）、`UIConst.gs`（四种窗口行为）和 `WindowsConfig.gs`（绘制层级）。本项目直接注册场景和预制体里的实例，也支持运行时构造的 UI Toolkit 面板。

| 模式 | 打开页面时 | 关闭页面时 |
| --- | --- | --- |
| `Normal` | 独立显示，适合常驻 HUD | 只隐藏自己 |
| `StackOverlay` | 在上一页上叠加，保留其可见性 | 弹出当前层 |
| `StackCover` | 暂时隐藏之前的栈页面 | 恢复之前仍在栈中的页面 |
| `Interrupt` | 清空返回栈，再独立显示，例如需要终止旧流程的结算页 | 由 `Hide(id)` 关闭 |

## 接入

在游戏的 HUD 或场景控制器中创建一个 `UILayoutManager`，让属于同一条导航链的页面共用该实例。注册后页面初始隐藏。UI Toolkit 可在建立元素树后注册。HUD 保留数值、按钮事件和动画逻辑。

```csharp
layouts.Register("Town", townCanvas, UILayoutMode.StackCover);
layouts.Register("Workshop", workshopElement, UILayoutMode.StackCover);
layouts.Replace("Town");
layouts.Show("Workshop");
layouts.CloseTop();
```

- `Replace(id)` 将一个栈页面设为新的导航起点，关闭原先的返回链。`Show(id)` 打开页面。重复显示已打开的页面不会重复入栈。`CloseTop()` 返回上一页，栈空时返回 `false`。
- `IsOpen(id)` 包含暂时被遮盖的页面，`IsVisible(id)` 表示管理器当前允许显示。父对象或 Canvas 的显示状态仍由它们自己的注册项控制。`VisibilityChanged` 在布局显示或隐藏时通知订阅者。
- 注册 `GameObject` 时切换 `activeSelf`。需要让挂在同物体的玩法脚本继续运行时，传入 `Canvas`，系统只切换 `enabled`。UI Toolkit 元素通过 `style.display` 切换。将显示权交给管理器后，应移除原来的手动隐藏 class 和直接开关页面的代码。
- 同一父节点内，后来打开的栈页面排在较早页面之前。不同 Canvas 沿用预制体的层级；可在注册 Canvas 时传入 `sortingOrder`，例如将战斗 HUD 与顶部弹窗放在不同渲染层。跨 UI Toolkit 面板的前后关系由原有 PanelSettings 排序控制。
- 动态替换页面时，先 `Unregister(id)` 再销毁旧目标并注册新实例。每个管理器的 ID 独立。玩法快捷键应遵从当前游戏阶段或教程输入许可。

## 验证

Unity 菜单 `Tools > Peter28 > UI Layout > Verify Navigation` 会在临时场景中检查两个 Canvas、两个 UI Toolkit 元素和独立 HUD 的叠加、遮盖、返回、替换及重复打开。[回归代码](TestCode/Editor/UILayoutChecks.cs)
