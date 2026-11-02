# VECTOR：3D FPS 移动与战斗原型

Unity 6.6 / URP / Input System。系统目录为 `Assets/System/FPSSystem/`，命名空间为 `Peter28.System.FPSSystem`。

## 试玩

打开 `VectorArena.unity`，进入 Play，按 Enter 或点击开始。编辑器菜单 `Tools > Peter28 > FPS > Open Vector Arena` 也可以打开场景。

Windows 独立版位于项目根目录的 `Builds/VectorFPS/VectorFPS.exe`。分发时请保留整个 `VectorFPS` 文件夹。

| 输入 | 行为 |
| --- | --- |
| WASD / 鼠标 | 移动 / 视角 |
| 左 Shift | 向前冲刺 |
| Space | 跳跃；滑铲中跳跃保留水平惯性 |
| 左 Ctrl / C | 按住蹲伏；速度足够时按下触发滑铲 |
| 鼠标左键 | 自动步枪射击 |
| 鼠标右键 | 瞄准，降低视野角和移动速度 |
| R | 换弹；弹匣打空后自动换弹 |
| Esc / Enter | 暂停 / 继续 |
| F5 | 重开当前挑战 |

## 移动机制

- 行走 6.2 m/s，冲刺 10.5 m/s，蹲伏 3.2 m/s。
- 冲刺中按 Ctrl/C 滑铲；也可在落地前预输入。滑铲持续约 0.95 秒，速度随摩擦衰减，并有 0.35 秒冷却。
- 滑铲允许有限转向，坡面会影响滑动速度。滑铲跳保留惯性；落地后普通地面移动重新收敛到目标速度。
- 空中使用方向加速，可侧移、反向制动和重新转向；限制最大水平速度 15 m/s，不提供二段跳。
- 跳跃缓冲 0.15 秒、滑铲缓冲 0.2 秒、离地跳跃宽限 0.12 秒。缓冲事件消费一次后清除。
- 低矮通道自动阻止起身，碰到头顶时终止上升；场景包含滑铲通道、坡道、跳跃练习块和掩体。
- 参数可在 Player 的 `FpsMotor` Inspector 中调整。

## 战斗与 AI

玩家步枪采用射线命中，30 发弹匣、约 10.5 发/秒、1.35 秒换弹，头部命中造成 1.8 倍伤害。演示使用无限备用弹药，波次切换补满弹匣。

敌人使用已烘焙的 NavMesh 绕障寻路，拥有巡逻、追击、搜索和攻击状态。攻击前有 0.45 秒面罩提示；敌方可见弹丸通过连续球体扫掠检测碰撞，可以靠移动和掩体躲避。

挑战有三波，分别 5、7、9 个敌人。清空一波后休息 3 秒并恢复生命。玩家 4 秒未受伤后每秒恢复 18 生命。第三波清空获胜，死亡进入结算，支持重开。

## 文件职责

- `Runtime/`：输入、缓冲、CharacterController 移动、生命、武器、AI、弹丸及程序化音效。
- `TestCode/`：演示场景、HUD、波次管理、验证脚本、材质、导航数据和敌人预制体。
- `TestCode/Editor/`：场景生成、验证与 Windows 构建工具，隔离于运行时构建。

场景、枪械和敌人为程序化几何占位模型。移动参考现代 FPS 的冲刺、滑铲和惯性设计，不复刻 COD 的具体实现；此版本是可扩展的玩法原型。

## 重建与验证

`Tools > Peter28 > FPS > Create Vector Arena` 可重建演示。重建会覆盖生成场景和演示材质，请先保存并备份自行修改的演示内容；不会更改其他系统。NavMesh 由生成工具烘焙。

通过已安装的 Unity CLI：

```powershell
unity command fps_create_demo
unity command editor_play
unity command fps_verify_play
```

验证在真实 Play 模式下运行，约十余秒后写入 `Logs/FPSVerification.txt`。它会自动接管玩家并检查输入消费、过期、冲刺、滑铲、惯性跳、空中转向、落地输入缓冲、离地宽限、头顶检测、射击、换弹、敌人子弹、绕障路径、暂停、波次、胜利、死亡和重开。验证完成后停在暂停画面，按 Enter 继续。

```powershell
unity command editor_stop
unity command fps_build_windows --timeout 60
unity command fps_build_status
```

构建命令会排队执行，状态命令返回 RUNNING / SUCCESS / FAILED，并写入 `Logs/FPSBuildResult.txt`。构建仅包含本演示场景，不替换项目的 Build Settings 场景列表。

独立程序加上 `-fps-verify` 参数可以执行同一组检查，结果写入工作目录的 `Logs/FPSPlayerVerification.txt`，通过时以退出码 0 自动退出。
