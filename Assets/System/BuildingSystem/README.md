# 3D 地图建造原型

场景：`TestCode/BuildingSandbox.unity`。打开后点击 Unity 的 Play。
重新生成场景：`Tools > Peter28 > Building > Create 3D Building Sandbox`。
生成前保存当前场景；工具不会覆盖未保存的场景改动。

## 操作

| 输入 | 功能 |
| --- | --- |
| 按住 Tab，移动鼠标，松开 Tab | 圆形菜单：地板、墙体、坡道、立柱 |
| 1 / 2 / 3 / 4 | 直接选择对应建筑 |
| 鼠标移动 | 地面预览，3 米网格吸附 |
| 左键 / 右键 | 建造 / 拆除鼠标指向的实体 |
| R | 旋转 90 度；墙体绕网格中心切换四条边 |
| Q / E | 降低 / 提高建造层，层高 3 米，0–4 层 |
| Z / Y | 撤销 / 重做建造或拆除 |
| WASD / 中键拖动 / 滚轮 | 相机平移 / 环视 / 缩放 |
| Home / Esc | 相机复位 / 暂停与恢复建造 |
| F5 / F9 | 保存 / 载入本机 JSON 地图 |

Tab 菜单中心是死区：指针在中心时不改变当前选择。指针离开中心后，方向决定选择。
它是按住选择的轮盘，松开后返回预览；松开 Tab 本身不会建造。

## 地面预览到建造的流程

1. `BuildingController.UpdateTarget` 从相机生成鼠标射线，与当前层的水平面相交。
2. 将交点除以 `3` 再四舍五入，得到整数网格坐标 `Vector3Int`。
3. 组合建筑种类、网格坐标、四分之一圈旋转，得到 `BuildRecord`。
4. `Validate` 检查数据、边界、重复槽位、支撑和 `Physics.OverlapBox` 重叠。
5. `BuildPreview.Show` 将无碰撞的半透明模型放到相同坐标，青色表示允许，红色表示拒绝。
6. 左键调用 `TryPlace`，同步物理并重新验证，成功后创建实体和碰撞器，记录进 `Pieces`。
7. 保存时只写 `BuildRecord` 列表；载入时按记录重新构造几何体。

预览和实体共用 `BuildGeometry` 的尺寸、局部中心和几何生成逻辑。
预览对象不带启用的 Collider，因此不会射线命中自己，也不会影响重叠检查。
确认放置会再次调用同一个 `Validate`，防止把预览颜色当作实际建造权限。

### 为什么墙体不在格子中心

地板、坡道、立柱以格子中心为原点；墙体的局部中心为 `(0, 1.5, -1.5)`。
绕 Y 轴旋转后，同一个网格坐标可以表示四条边。
`SameSlot` 比较墙体实际边中心，因此相邻格子的同一条墙不会重复建造。

### 地面与支撑

零层在候选格的 3 × 3 个采样点向下发射射线，要求命中允许建造、接近水平且高度接近 0 的 `BuildSurface`。
这能拒绝地面边缘、空洞和明显坡面；场景中的集装箱与抬高平台通过物理重叠检查拒绝建造。
射线位置来自当前层平面，实体建筑不会遮挡鼠标定位到网格的过程。

上层需要同格地板，或下一层同格的墙、柱、坡道；上层地板还可以连接到同层相邻地板。支撑沿连接关系搜索到地面，防止建筑自支撑或循环支撑。
拆除或撤销后会检查剩余建筑支撑，不允许直接移除导致上层失去支撑的建筑。
建造完成后，可以保留当前种类继续逐个点击建造。

### 保存与载入

文件为 `Application.persistentDataPath/BuildingPrototype.json`，实际绝对路径可在 `BuildingController.SavePath` 查看。载入会分批处理已具备支撑的建筑，不依赖 JSON 记录顺序。
F9 会用存档替换当前的运行时地图。版本、条数、每条记录和碰撞会校验；失败时恢复原来的地图。
不自动覆盖保存文件；退出 Play 会丢弃未按 F5 保存的运行时操作。

## 代码入口

| 文件 | 职责 |
| --- | --- |
| `Runtime/BuildingController.cs` | 输入、鼠标定位、验证、放置、撤销、拆除、存档 |
| `Runtime/BuildPreview.cs` | 半透明预览、边框、圆形地面光标 |
| `Runtime/BuildGeometry.cs` | 建筑尺寸、中心偏移、共用几何体 |
| `Runtime/BuildRecord.cs` / `BuildMap.cs` | 可持久化的地图数据 |
| `TestCode/BuildHud.cs` / `BuildRadialGraphic.cs` | 中文操作提示、圆形菜单 |
| `TestCode/BuildCamera.cs` | 3D 场景观察相机 |
| `TestCode/Editor/BuildingDemoBuilder.cs` | 生成独立场景和材质资源 |
| `TestCode/Editor/BuildingVerification.cs` | 运行验证、画面截图 |

## 原型边界与下一步

- 当前是 Play 模式下的地图编辑体验，采用自由观察相机。尚未做第三人称角色、资源消耗、联网和独立 SceneView 笔刷。
- 使用水平网格，地面基准为 Y=0。真实起伏地形需要增加高度采样、基础柱或地形修整策略。
- 支撑是连接到地面的格子图搜索，不是承重模拟；同层地板允许连续悬挑，未做最大悬挑距离。
- 坡道以十级台阶近似；占用检查使用完整外接盒，规则偏保守。精确异形结构可以改为占用格、连接插槽或逐形状相交检查。
- 目前用程序生成白模建筑，后续可把生成入口替换为 Prefab；保持相同的网格原点、尺寸、连接点和验证接口即可。
- 这个原型可将 `BuildRecord` / `Validate` / 实体生成复用于正式游戏与编辑器。下一步建议拆出无输入依赖的地图模型，再分别接运行时角色输入和 Unity Editor 工具。

验证命令（在该场景 Play 后执行）：`unity command building_verify`。
结果输出到 `Logs/BuildingVerification.txt`；截图命令：`unity command building_capture`。
