# 带对象池的 LoopScrollRect 封装

新增文件位于 Runtime 的同级目录，命名空间为 `Peter28.System.LoopScrollSystem`。

| 文件 | 职责 |
| --- | --- |
| LoopScrollRectPoolSource.cs | 分配、回收、按模板分池、刷新数据、释放克隆对象 |
| LoopScrollRectPrefab.cs | Inspector 中的一组 Key / Prefab 配置 |
| LoopVScrollRectEx.cs | 纵向滚动组件，自动连接 Pool 与开源接口 |
| LoopHScrollRectEx.cs | 横向滚动组件，自动连接 Pool 与开源接口 |

## 与 m94 的关系

采用相同的结构：单模板使用 `Stack<Transform>`；多模板使用 `Dictionary<string, Stack<Transform>>`。池空时 Instantiate，回收时禁用并移动到 Content 外的 `Loop Pool` 节点，下次分配时 Pop。每个 Scroll 实例拥有自己的池。

两个 Ex 组件都继承开源的 Multi 版本（包括单模板模式），这样滚动产生的回收与分配会经过我们的对象池。开源组件仍然负责可见范围、索引、布局位置和滚动计算。

用 C# Action / Func 替代 m94 的 GsFunction。用独立字典记录对象所属模板，修改格子名称不会回错池；重复归还会抛出异常。

## 接入

右键 Canvas → UI → Loop Vertical Scroll Rect / Loop Horizontal Scroll Rect 创建 Ex 组件，预配置 Content、格子模板与布局，不附带 Demo 数据脚本。带 `(origin)` 后缀的两个入口保留开源原版，不自动连接本对象池。

1. 在已有 LoopScrollView 上使用对应的 Ex 组件，配置 Content、Viewport、方向和布局。不要在同一个对象上保留旧 Scroll 组件。
2. 配置 PrefabItems。单模板取第一项；多模板开启 UseMultiPrefabs，并为每项设置唯一 Key。Key 留空时使用模板名称。格子需要 RectTransform 和正确的布局尺寸。
3. 在业务组件的 Start 中注册回调，然后设置 totalCount 并 RefillCells。Awake 会在配置完整时初始化空池；不要依赖 Inspector 的 Total Count 自动填充。

下面的方法可放进业务组件，scroll 引用 Inspector 已配置好的 Ex 组件：

```csharp
private void InitializeBag(LoopVScrollRectEx scroll)
{
    scroll.Init();
    scroll.SetInitCallback((key, cell) =>
    {
        // 仅在创建新克隆时执行：缓存组件、建立一次性的事件监听。
    });
    scroll.SetRefreshCallback((cell, index) =>
    {
        // 每次格子绑定索引时执行：使用背包数据[index]刷新图标、数量等。
        cell.name = "Item " + index;
    });
    scroll.SetReturnCallback(cell =>
    {
        // 可选：停止格子动画、取消旧的异步加载等。
    });
    scroll.totalCount = 1000;
    scroll.RefillCells();
}
```

多模板还必须在 RefillCells 前设置类型选择回调，其返回值对应 PrefabItems 中的 Key：

```csharp
scroll.SetSelectTypeCallback(index =>
{
    return index % 2 == 0 ? "Equipment" : "Material";
});
```

刷新回调需要重置所有会随数据变化的状态。点击事件应读取格子当前绑定的数据，不要永久捕获首次初始化时的索引。不要自行 Destroy 正在使用或已经回收的格子。

## 尺寸与生命周期

- `SetCalcSizeCallback(Func<int, int, float>)` 是可选项，适配 1.1.5 的 GetItemsSize(start, end)。按该接口提供指定索引区间沿滚动轴的尺寸；网格需考虑行列与间距，不能一律用物品数乘单格尺寸。普通等尺寸列表可以不设置。
- `ClearCells()`：清空显示并回收到池里，保留克隆对象供后续使用。
- `RefillCells()`：重新填充可见范围，不会因为 totalCount 是 1000 就创建 1000 个格子；实际数量取决于视口和缓冲区域。
- `Dispose()`：通过 Ex 组件调用，清空显示、销毁池中所有克隆并解除接口连接。组件销毁时也会释放池。运行时 Destroy 在帧末生效。
- Init 是幂等的；初始化后修改模板配置，需要先 Dispose，再 Init 并重新注册回调。
- Pool.CreatedCount / AcquireCount / ReturnCount / IdleCount 可用于观察创建、分配、回收、空闲数量；CreatedCount 是累计创建次数。
- 场景中放在 Content 下的已配置模板会被移到 Scroll 根节点并隐藏，以免参与布局；模板本身不会被池销毁。

Demo 的右键创建入口已移除。测试工具仍可通过 LoopScrollMenu.CreatePooledScroll 创建示例。附带的 LoopScrollExExample 只负责绑定 1000 条示例数据；接入业务时移除该示例组件，注册自己的回调。对象池在运行时自动创建。现有 UIScene Demo 仍使用原来的 PooledLoopDemo。

验证脚本：`Assets/System/LoopScrollSystem/TestCode/Editor/VerifyLoopPoolSource.cs`。在 Play 模式调用 Main，覆盖横/纵向 × 单/多模板的创建、回收、重用、改名、重复归还、尺寸回调、清空重填及释放。
