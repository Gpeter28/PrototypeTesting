# 摄像机系统

命名空间：`Peter28.System.CameraSystem`。独立于 DialogueSystem，可直接用于其他系统；不依赖 Cinemachine 或 DOTween。

在 Camera 对象上添加 CameraDirector，通过 ICameraDirector 使用：

| 接口 | 功能 |
| --- | --- |
| Capture() | 返回世界位姿和镜头参数快照 |
| Restore(state) | 停止当前过渡，恢复快照 |
| MoveTo(position, rotation, duration) | 平滑移动、旋转；rotation 可包含任意轴偏转 |
| ChangeParameters(parameters, duration) | 平滑改变 FOV、近远裁剪、正交尺寸、LensShift；正交模式在结束时切换 |
| StopTransitions() | 停止全部过渡并保持当前状态 |

MoveTo 与 ChangeParameters 返回 CameraTransition，可查询 IsComplete / IsCancelled，或调用 Cancel。CameraDirector.Update 使用未缩放时间自动驱动；同一通道的新请求取消旧请求，位姿和参数两个通道互不取消。不要在外部再次 Tick 自动驱动中的句柄。

建议先 Capture().Parameters，修改需要变化的字段，再传给 ChangeParameters，避免未赋值字段覆盖原值。参数会限制 FOV 至 1–179 度、near 至至少 0.01、far 大于 near、正交尺寸为正值。切换正交/透视不是连续插值，发生在过渡末尾。LensShift 由 Unity Camera 的物理摄像机设置决定显示效果；本版不会切换物理摄像机模式。

CameraDirector 不管理镜头跟随脚本的控制权。接入时需暂停其他持续写入同一 Camera 的控制器。DialogueSystem 自动保存/恢复对话镜头，但普通外部调用由调用方自行保存和恢复。

编辑模式独立验证：

```powershell
unity command eval 'return Peter28.System.CameraSystem.VerifyCameraSystem.Run();' --format json
```
