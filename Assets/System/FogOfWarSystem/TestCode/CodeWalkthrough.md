# Square、障碍物与网格：代码阅读路线

## 先分清两个“方块”

网页里的障碍方块是一个几何对象，原版 Haxe 将其命名为 `Block`，保存中心坐标和半边长。`loadMap` 把它转换成四条边，随后按端点角度扫描，生成可见区域。

本项目没有引入这个类型，也没有实现文章的角度扫描。项目中的场景 Cube/墙体由 `BoxCollider.bounds` 提供占地范围，然后写入网格。一个场景方块通常覆盖多个网格格子。

如果你看到的某个移植版使用 `Square` 类型，应先确认该版本的字段定义；不要将它直接理解成这里的一个迷雾格子。

参考网页：https://www.redblobgames.com/articles/visibility/

![障碍物、网格与视线的对应关系](Previews/CodeWalkthrough.png)

## 与网页相关的部分在哪里

| 网页中的思路 | 项目对应位置 | 区别 |
| --- | --- | --- |
| 取得障碍物形状 | `FogDemoObstacle.Rasterize`，FOW-5 | 网页拆成线段，这里填入阻挡网格 |
| 障碍截断观察者视线 | `FogLineOfSight.IsClear`，FOW-7 | 网页按角度扫描，这里用 DDA 检查经过的格子 |
| 将视野限制在一定距离 | `FogVisibility.Reveal`，FOW-6 | 枚举候选范围后，以实际水平距离筛选圆形 |
| 距离越远显示越弱 | `FogVisibility.Reveal` 的 `SmoothStep`，FOW-8 | 得到视觉强度，后续再做遮挡边缘过滤 |
| 多个观察者的结果合并 | `FogWorld.Tick`，FOW-9 | 所有观察者写入同一轮 Visible，并保留 Explored |

这些是思路上的对应，不代表原网页代码被复制进项目。高度柱比较、网格探索记忆、纹理过滤及材质接入是当前实现自己的流程。

## 我怎样取得场景中的那个“Square”

当前项目直接从方块上的碰撞体取得范围：

```csharp
Bounds bounds = boxCollider.bounds;
Vector2 centerXZ = new Vector2(bounds.center.x, bounds.center.z);
Vector2 halfSizeXZ = new Vector2(bounds.extents.x, bounds.extents.z);
float topHeight = bounds.max.y;
```

- `centerXZ` 是占地中心。
- `halfSizeXZ` 是两个方向的半尺寸，不是完整边长。
- Unity 的世界 Y 是高度，俯视图用 XZ；网页二维坐标的第二个方向对应这里的 Z。
- 如果 X/Z 半尺寸相等，它的世界 AABB 占地是正方形；不相等就是长方形。
- 不要直接用 `transform.localScale` 代替世界占地，因为物体可能有父级缩放或局部 Collider 偏移。
- `bounds` 是世界轴对齐包围盒。方块旋转后，占地会被保守扩大，并不是精确的旋转轮廓。

如果接入的是原网页扫描算法，需要从这个矩形的四个角构造四条线段；本项目则直接调用 `Rasterize` 写入阻挡格子，DDA 不需要四条轮廓线。

## 我怎样取得某个“网格格子”

格子不对应一个 GameObject，也没有单独的 Square 实例。先拿到初始化后的 `FogWorld.Grid`，用世界位置转换坐标，再根据索引读取数组：

```csharp
FogGrid grid = world.Grid;
if (grid == null)
{
    return;
}

if (!grid.WorldToCell(target.position, out int x, out int z))
{
    return;
}

int index = x + z * grid.Width;
Vector3 cellCenter = grid.CellCenter(x, z);
bool isWall = grid.Blocked[index];
bool isVisible = grid.Visible[index];
bool wasExplored = grid.Explored[index];
float groundHeight = grid.Ground[index];
float obstacleTop = grid.OccluderTop[index];
```

上面的 `world` 是场景中的 FogWorld 引用，`target` 是你想查询的 Transform。示例应放在已有组件的方法中，在 `FogWorld.Initialize` 完成后执行；它不是需要复制到项目里的完整脚本。

含义不同：

- `Blocked` 说明格子中有墙，不等于这个格子不可见；第一面墙可以被观察到。
- `Visible` 是本轮计算的地面可见结果。
- `Explored` 是本次运行中的历史记忆，不等于敌人仍然可见。
- 判断一个具体敌人是否可见，应调用 `world.IsTargetVisible(targetSamplePoint)`。高度模式下，敌人身体可能越过矮墙，而它脚下地面不可见。

## 用一个具体数字走一遍

演示网格的定义在 `FogDemo.Awake`，标记 FOW-1：

```csharp
FogGrid grid = new FogGrid(96, 80, 0.5f, new Vector2(-24f, -20f));
```

这代表地图最小角点为 X=-24、Z=-20，每格 0.5m；Origin.y 保存的是 Z，不是世界高度。

假设有一个示例障碍，其中心 XZ=(-10,-8)，世界占地为 2m×2m，那么：

- X 范围是 [-11,-9]，Z 范围是 [-9,-7]。
- FOW-5 会写入 x=26..29、z=22..25，共 16 个格子。
- 最大边界向内偏移，避免恰好接触格线时，把方块外侧的格子一起标记。
- 世界点 (-10.25, 任意高度, -8.75) 落在格子 (27,22)。
- 数组索引为 27+22×96=2139。
- 该格中心是 (-10.25, Ground[2139], -8.75)。

因此“取得格子 (27,22)”在这里就意味着取得坐标和索引 2139，然后访问同索引的几组数据。图中数字用于解释映射，不代表演示场景中已经放置了这个示例方块。

## 怎样让自己的 Cube 挡住迷雾

当前演示的自动收集逻辑在 `FogDemo.Awake` 的 FOW-5：

1. 给 Cube 添加/保留 BoxCollider。
2. 添加 `FogDemoObstacle` 组件。
3. 将其放进带有 `FogDemo` 的演示根对象子层级。
4. 进入 Play Mode，初始化会调用它的 `Rasterize(grid)`。

只有 Renderer 的装饰方块不会自动挡视野。运行中新增、移动或删除的障碍也不会自动更新，因为此原型只在初始化时栅格化一次；不要把它当成动态障碍系统使用。

脱离演示组件接入自己的地图时，可以在网格初始化阶段自己调用每个障碍的 `Rasterize`，或直接填充 `Blocked`、`OccluderTop`。高度模式还需要正确的地面高度 `Ground`。

## 代码里的标记按这个顺序读

1. **FOW-1**：定义地图原点、尺寸与格子大小。
2. **FOW-2**：了解同一个 index 对应哪些数组。
3. **FOW-3 / FOW-4**：世界坐标与格坐标互相转换。
4. **FOW-5**：把场景方块的 Bounds 写入阻挡格子。
5. **FOW-6**：枚举视野半径内的候选格子。
6. **FOW-7A～7C**：DDA 依次进入格子，遇到阻挡提前结束。
7. **FOW-7D / FOW-7E**：比较平面版与高度版的遮挡规则。
8. **FOW-8**：写入当前可见、探索记忆和视觉强度。
9. **FOW-9**：每轮合并观察者，再交给 FogMask 生成渐变纹理。

注释标记可通过全项目搜索 `FOW-` 找到；本次标注不修改游戏计算逻辑。
