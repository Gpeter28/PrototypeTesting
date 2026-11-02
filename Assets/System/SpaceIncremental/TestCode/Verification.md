# 验证记录

日期：2026-10-23（Asia/Hong_Kong）。项目 Unity 6000.6.0f1，Entities 6.6.0，Unity CLI 1.0.0-beta.13。本次通过现有 Pipeline 连接实际编辑器，使用 Unity API 创建场景、网格、配置和材质；未手写场景/资源 YAML。

| 检查 | 实际结果 |
| --- | --- |
| 新脚本编译 | `recompile_status`：completed，failed=false，无编译错误 |
| `VerifySpaceSession.Run()` | 通过：燃料、满仓、紧急救援、结算幂等、升级效果、失败回滚/重试、溢出、JSON 往返、备份恢复与 schema 保护 |
| `VerifySpaceCombat.Run()` | **34 项通过**：独立 World、移动/快照分离、负坐标网格、动态半径、相对移动扫掠与最近命中、单次奖励、寿命/容量、重置/释放、1200 敌机与 128 弹体 smoke |
| `VerifySpaceIntegration.Run()` | **147 项通过**，包括重复执行的辅助检查：真实 Awake、Space/W/R 键盘事件、斜向归一化与圆形边界、自动射击、货舱、返航、购买、第二实例重新加载、燃料与救援、0.75 秒卡顿追帧上限 |
| 实体与场景对象 | 集成检查在同一实例创建 1200 敌机，GameObject 数量不随实体数增加 |
| UI 操作 | 在实际 UIDocument 上向出航按钮发送 PointerDown/PointerUp，阶段从 Hangar 变为 Flying |
| Play Mode 退出 | 修复并回归：Unity 先释放 World 后，包装器再次清理安全；实际退出未新增生命周期异常 |
| 画面 | 1440×900 船坞与战斗布局已截图并人工查看；中文显示正常、无布局遮挡主要操作 |
| Windows Development 构建 | **Succeeded，0 errors**，StandaloneWindows64，Mono，约 248.8 MB，构建约 99.8 秒 |
| 独立 Player 启动 | 隐藏 batchmode 进程完成引擎、D3D11、输入系统与场景初始化，检查日志未见异常；检查后只结束本次启动的 PID |

领域与集成验证均使用专用临时存档。视觉检查中产生的首次默认预览进度已按已知内容精确清理，最终默认存档不存在，玩家可从零开始。钓鱼存档与其他既有进度未修改。

## 构建产物与警告

运行入口：`G:/src/Unity6/PrototypeTesting/Builds/SpaceIncremental/SalvageProtocol.exe`。完整目录需一起保留，不能只复制 EXE。简要构建结果见 `BuildSummary.json`。

此次构建有 491 条警告，主要来自项目既有 AI Inference/Sentis 着色器、引擎调试着色器裁剪，以及缺少 Player RuntimePipelineConfig。没有涉及 `SpaceIncremental/InstancedUnlit` 的警告，日志确认该着色器的实例化变体在 DX11/DX12 均保留。Player 中没有启用 Unity CLI Runtime 服务；编辑器 CLI 正常工作，游戏本身不依赖该服务。

本次没有为减少这些既有包警告而修改项目依赖或全局渲染设置。

## 截图范围

- `Hangar.png`：零进度船坞界面。
- `Flight.png`：通过同一 Combat API 放入 180 架测试敌机后，短步推进并冻结的布局检查；不是自然生成节奏截图，也不是性能基准。

## 发现并修复的问题

1. 默认实例数据包含两个矩阵，单批不能简单取 1023；实例缓冲保守采用 500，并设置材质实例化与专用 shader variant。
2. 目标与发射点重合会产生零向量；主炮与僚机发射前检查方向，避免无效子弹。
3. 未来版本存档导致初始化失败时，HUD 可能没有订阅；销毁时安全判空。
4. Unity 在退出 Play Mode 时会先销毁 `World.All` 中的 World；`SpaceCombatWorld` 现在识别外部释放，查询计数返回零，重复 Dispose 安全。增加 4 项回归检查。
5. 可视导航边界是圆，移动也改为圆形半径约束，避免斜向越过视觉边界。

## 验证边界

这证明当前第一阶段闭环和指定边界可运行，不是完整商业游戏验收。尚未做目标设备 Player 帧耗时/GC/GPU 测量、密集同桶最坏情况基准、完整独立 Player 自动玩法回归、长线数值模拟或历史存档迁移。

战斗仍在主线程使用 EntityManager 和临时 NativeArray 查询快照；索敌会重新读取实体并构建网格。不能把这些结果解释为 Jobs/Burst 已完成、热路径零分配、上万单位稳定满帧，或所有表现只有一个 Draw Call。
