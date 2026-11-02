# ECS 入门：移动小方块

打开 `TestCode/EcsExample.unity`，点击 Play，并切换到 Game 窗口。
场景已生成；也可通过 `Tools > ECS Example > Create Demo Scene` 重新生成。

项目使用 Unity 6000.6.0f1，Entities 实际解析版本为 6.6.0。
这个示例只需要 Entities，不需要 Entities Graphics、SubScene 或 Baking。

## 先看效果

蓝色 A 组和橙色 B 组各有 64 个实体，在区域内移动并碰到边缘反弹。
两个区域只是教学界面的分类展示，位置都使用 0～1 的坐标。
白框代表同一个选中实体，其 Entity ID 在迁移后保持不变。

按以下顺序点击按钮：

1. **只改变速度数值**：选中方块反向移动，Archetype 和 Chunk 不变。
2. **给选中实体增删 FastTag**：方块在 A/B 区域间切换，Entity ID 不变，但 Archetype 和存储 Chunk 改变。示例同时调整速度，便于看出区别。
3. **每组增加 256 个实体**：组件组合不变；原 Chunk 满后分配更多 Chunk。界面显示实际数量、单块容量，并展示前 8 个 Chunk 的占用比例。
4. **重置**：销毁本演示创建的实体，再恢复每组 64 个。

## ECS 的三个部分

| 概念 | 示例 | 职责 |
| --- | --- | --- |
| Entity（实体） | `Entity`，界面显示 Index:Version | 一个身份 ID，用来定位组件数据 |
| Component（组件） | `EcsPosition`、`EcsVelocity`、`FastTag` | 数据或标记，不自己执行移动逻辑 |
| System（系统） | `EcsMovementSystem` | 查询需要的组件，统一执行移动逻辑 |

可以把传统的“每个对象都有一个 Update”转换为“一个 System 批量处理符合条件的数据”。
这里位置组件只有一个 `float2` 字段，速度组件也只有一个 `float2` 字段。
核心逻辑在 `Runtime/EcsMovementSystem.cs` 中：查询可读写的位置和速度，然后计算
`新位置 = 旧位置 + 速度 × deltaTime`。
`RefRW<T>` 表示可读写组件引用，`ValueRO` 读取值，`ValueRW` 修改值。

系统只要求实体具备位置和速度，因此可以同时处理 A、B 两种 Archetype。
它不依赖实体是否拥有 `FastTag`。橙色组更快是因为创建时设置了更大的速度数值，
并不是 `FastTag` 自己执行了什么逻辑。

## Archetype：组件类型的组合

本例创建两个 Archetype：

```text
A = { EcsPosition, EcsVelocity }
B = { EcsPosition, EcsVelocity, FastTag }
```

同一 World 中，**拥有完全相同组件类型集合**的实体属于同一 Archetype。
同样有位置和速度的两个实体，即使位置、速度数值完全不同，也属于 A。
Archetype 不是 C# 的继承关系，也不是某个 GameObject Prefab。

增加或删除组件会改变类型集合，所以属于结构变化（Structural Change）：

```text
给 A 实体添加 FastTag → 该实体进入 B 的 Chunk
给 B 实体删除 FastTag → 该实体进入 A 的 Chunk
仅修改速度字段        → 原 Archetype 和 Chunk 不变
```

迁移时 Entity 的身份和仍然存在的组件数据会被保留。
`FastTag` 没有字段，但它的存在仍然会改变 Archetype。
空 Archetype 可以继续存在，空 Chunk 则可以被释放；本演示只展示这两种业务组合，
默认 World 中还有 Unity 自己使用的其他 Archetype。

## Chunk：存放数据的内存块

Archetype 决定数据布局，Chunk 是实际存放该布局数据的内存块。
Unity Entities 的 Chunk 是 16 KiB；一个 Archetype 可以拥有多个 Chunk。
一个 Chunk 内的实体属于同一个 Archetype，但同一个 Archetype 的实体不一定都在同一个 Chunk。

下面是简化后的 A 组 Chunk。每一列下标对应同一个实体：

```text
Chunk 0（Archetype A）
Entity ID 数组 : [ e0, e1, e2, ... ]
Position 数组  : [ p0, p1, p2, ... ]
Velocity 数组  : [ v0, v1, v2, ... ]
                    ↑
                  同一实体
```

这叫按组件类型分别连续存放（SoA）。System 可以顺序访问所需数据，减少零散内存访问。
Chunk 满了就需要另一个 Chunk，**不会因此创建一种新的 Archetype**。

单块能放多少实体与组件大小、对齐、头部以及版本中的数量上限有关，
不是简单用 `16 KiB / 两个组件大小` 得到最终容量。
本项目 Entities 6.6.0 中，此示例验证到的单块容量是 128；界面始终通过
`ArchetypeChunk.Capacity` 和 `Count` 读取实际值。
删掉或迁移某个实体后，原 Chunk 的最后一个实体可能填补空位，所以不要依赖实体在 Chunk 中的固定顺序。

## 建议阅读顺序

1. `Runtime/EcsPosition.cs`、`EcsVelocity.cs`：最简单的数据组件。
2. `Runtime/FastTag.cs`：没有数据字段的标记组件。
3. `Runtime/EcsMovementSystem.cs`：同一个查询处理两种 Archetype。
4. `TestCode/EcsExampleDemo.cs` 的 `Start`、`Spawn`、`ToggleTag`：创建与迁移。
5. 同一文件的 `DrawGroup`：通过查询读取真实 Chunk 数据。

`EcsExampleDemo` 是 MonoBehaviour 教学外壳，只负责创建实体、按钮和绘图。
移动数据和移动计算都在真正的 ECS 中；方块没有逐实体 GameObject。
为保持概念简单，暂未加入 Job、Burst、EntityCommandBuffer 或渲染系统。
GUI 每次绘制会读回数据和分配临时数组，因此这个演示不用于衡量 ECS 性能。

不要在遍历组件引用时直接增删组件；结构变化会使现有引用失效。
实际项目中可用 EntityCommandBuffer 收集操作，再在合适的时机统一回放。
本例的结构变化由按钮触发，在移动系统遍历之外执行。

## 验证与官方资料

运行 `Tools > ECS Example > Verify ECS Concepts` 可在独立临时 World 内验证移动、边界反弹、
数据修改、组件增删、数据保留与超过单块容量后的 Chunk 分配，结束后自动释放临时 World。

- [Entities 6.6：Archetype 和 Chunk](https://docs.unity3d.com/Packages/com.unity.entities@6.6/manual/concepts-archetypes.html)
- [结构变化](https://docs.unity3d.com/Packages/com.unity.entities@6.6/manual/concepts-structural-changes.html)
- [SystemAPI.Query](https://docs.unity3d.com/Packages/com.unity.entities@6.6/manual/systems-systemapi-query.html)
