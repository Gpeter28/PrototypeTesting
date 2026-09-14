# 背包滚动实验与选型

场景：`Assets/Scenes/UIScene.unity`。进入 Play，滚轮/拖拽滚动；Switch Mode 切换连续滚动与分页。Previous / Next / Last Page 导航，Reverse 倒序，Empty 清空，Reset 1000 恢复。界面显示数据量、池容量和累计绑定次数。导航页码是按钮的跳转目标，不是随手动滚动更新的当前页。

## 最终抉择

**本项目的等尺寸、1000 件物品、一屏 50 格背包，采用原生 uGUI ScrollRect + 固定尺寸虚拟网格。** 保留有限列表的开头和结尾，不让物品无限首尾循环。若产品要求严格的 20 页翻页，直接复用 50 格即可，不需要连续虚拟滚动；本实验同时保留这个模式。

uGUI ScrollRect 提供拖拽、惯性、边界和滚动条接口，不提供数据绑定与格子回收；RectMask2D 的裁剪不会自动消除 1000 个实例的创建与组件开销。UI Toolkit 的 ListView 自带虚拟化，但不值得只为这个 uGUI 背包迁移整套 UI。

## 本实验的结构

- Runtime/VirtualInventoryGrid：只负责几何布局、池和索引，以绑定回调连接业务。
- TestCode/InventoryDemoItem：1000 条普通 C# 数据，不是 1000 个 GameObject。
- TestCode/InventoryDemoCell：重绑名称、数量、背景、当前 ID；按钮只注册一次，点击时读取最新 ID。
- TestCode/InventoryScrollDemo：翻页、倒序、选中和测试按钮。选中用稳定物品 ID，不用池槽位。
- TestCode/Editor/BuildInventoryDemo：通过 AssetDatabase.MoveAsset 移动场景，保留 GUID，生成 UIScene 界面。已有实验不会被覆盖。
- TestCode/Editor/VerifyInventoryDemo：在 Play 中验证边界、分页和池容量。

10 列，每格 94×76，间距 6，视口 994×404，整屏恰好 5 行。1000 条数据共 100 行，Content 高度 8194；视图只创建 `(ceil(404 / 82) + 2) × 10 = 70` 个格子。一个隐藏模板不计入池容量。

关键计算（零基索引）：

```text
rowCount = ceil(itemCount / columns)
contentHeight = rowCount * (cellHeight + spacingY) - spacingY
firstRow = max(0, floor(scrollY / strideY) - 1)
dataIndex = row * columns + column
poolSlot = dataIndex % poolCount
cellPosition = (column * strideX, -row * strideY)
```

小范围滚动但首行不变时不重绑；跨一行通常只重绑进入范围的 10 格；直接跳到 999 也最多检查/重绑池容量，不需要逐条跨过前面 999 项。Content 始终代表全量尺寸，格子在其中使用绝对位置，因此无需补偿原生 ScrollRect 的拖拽起点，也无需 GridLayoutGroup / ContentSizeFitter。

分页时把绑定索引映射到 `page * 50 + localIndex`，当前数据量为 50，隐藏多余池格；切回连续滚动保留暖池，所以运行本实验后分页模式仍可能显示 Pool=70，但只有 50 格激活。只做分页的独立产品初始只需 50 格。

范围限制：这是固定列数/等尺寸竖向网格实验，未实现异高项、横向模式、物品拖放、异步图标加载、网络分页和生产背包业务。窗口按 CanvasScaler 缩放，未做响应式列数切换。绑定文本仍会产生字符串分配，不能声称零 GC；池不增长也不能等同于帧率或 Draw Call 优化的实测结果。后续接 Addressables 图标必须在回调中校验物品 ID/绑定版本，取消旧请求；重绑时重置角标、冷却、选中和监听状态。

## 指定路径源码分析

实际路径为 `D:/TempUseCodeInterview/m96/client/client/Packages/com.gbits.unity.jszx.game.kit@1.0.3/Runtime/LoopScrollRect/`，`@1.0.3` 是目录名的一部分。只读分析，没有把该项目源码复制进当前项目。

1. **LoopScrollRectBase.cs** 直接继承 UIBehaviour，实现拖拽、滚轮、Canvas 和布局接口，不是简单继承 Unity ScrollRect 的几行扩展。`totalCount` 管总数量，`itemTypeStart / itemTypeEnd` 管当前实例区间；实际处理上限是 end exclusive，代码注释中的 `[0, totalCount]` 不应作为业务索引约定。负数量用于无界模式，1000 件背包应设 1000，不应设 -1。
2. **LoopVerticalScrollRectMulti.UpdateItems** 比较 viewBounds 与 contentBounds，越出阈值就 DeleteItemAtStart/End，需要填充就 NewItemAtStart/End。垂直网格要求 FixedColumnCount。快速跨多屏时用当前行的平均高度估算跳过行数，再重新补齐。
3. **Base 的 New/Delete 方法** 以列数为单位补齐/移除一行，threshold 至少扩展到行尺寸的 1.5 倍。首端变化时同时补偿 Content.anchoredPosition、m_PrevPosition 和 m_ContentStartPosition，避免拖拽跳动。这是维护自定义滚动内核复杂性的来源。
4. **LoopScrollRect.cs** 是单模板路径：先标记两端临时删除的项，同一轮优先把这些节点移到另一端，未复用项才 ReturnObject。
5. **LoopScrollRectMulti.cs** 不使用上述临时池；删除就归还 prefabSource，再按模板类型获取。**LoopScrollRectGsSource.cs（Src 上一级）才包含实际 Stack 对象池**：单模板一个 Stack，多模板按名称分 Dictionary<string, Stack<Transform>>。只有池空才 Instantiate，归还时 SetActive(false) 并移出 Content。
6. **数据/创建职责分离**：LoopScrollPrefabSource.GetObject/ReturnObject 管实例；LoopScrollDataSource / MultiDataSource.ProvideData 管索引绑定。GsSource 将其转为 OnInitCallback / OnRefreshCallback / OnSelectTypeCallback / OnCalcSizeCallback。
7. **LoopVScrollRectEx.cs** 组装上述来源并转发回调；即使 UseMultiPrefabs=false，它仍继承 Multi 路径，因此仍经历归还池/重新获取，而不是单模板临时池分支。Init 中会访问 PrefabItems[0]，使用前要保证模板已配置，刷新前要设置数据回调。
8. **尺寸与滚动条**：GetSize 对网格读 cellSize，对普通列表读 preferred height。Base 的滚动位置/滚动条计算可借助 sizeHelper；GetItemsSize 在源码中用于累计位置/尺寸差值，不应仅凭名字就传单项尺寸。接入异高列表需要核对它的累计尺寸约定并验证首尾和跳转。

判断：它是通用循环列表架构，适用于已有该框架的项目；给固定背包单独搬入整套源码会带来滚动内核、布局、多模板和旧 API 的维护成本。此处只借鉴“数据与实例分离、对象池和可见区重绑”的设计。

## 常见实现对比

| 方案 | 工作方式 | 本项目取舍 |
| --- | --- | --- |
| 原生 ScrollRect + 1000 个子节点 | 原生滚动与裁剪，全量实例 | 可做基线，不作为本背包默认实现 |
| 严格分页 + 50 个复用格 | 每次换页绑定 50 条 | 若明确要求 20 页，这是首选 |
| ScrollRect + 固定尺寸虚拟网格 | 全量 Content 尺寸，少量池格绝对定位 | **当前连续滚动背包首选** |
| 开源 qiankanglai/LoopScrollRect | 数据源、模板源、首尾回收，支持多模板及尺寸辅助 | 需要通用 uGUI 列表时评估，需适配版本并回归 |
| 商业 EnhancedScroller / OSA | 提供复用列表框架与额外功能，具体网格组织按产品接口 | 多种复杂列表共用时再评估购买和接入成本 |
| UI Toolkit ListView | 官方内置虚拟化、makeItem/bindItem，可固定或动态高度 | 新项目已用 UI Toolkit 时优先；背包可按“一行多格”组织 |

以上是实现路线比较，不是市场占有率或跨插件性能排名。未购买或运行商业插件，未做它们与本实验的同机性能对比。

## 实际验证记录

Unity 6000.6.0f1 的干净 Play 会话中验证通过：1000 条数据/70 个池格、顶部/中部/尾部跳转、原生 normalizedPosition 跳转、选中后回收再返回、分页/倒序/清空、1/49/50/51/997 条数据的末尾不足行、200 次跨页跳转池容量不增长。通过相机临时渲染 Canvas 核对了 10×5 布局，随后恢复 Overlay 模式。未测移动设备帧率、实际触屏手势或异步图标。

编辑器运行中修改脚本触发域重载会丢失非序列化池缓存，旧实例仍在；此实验不支持这种热重载，修改脚本后请退出并重新进入 Play。正式运行的滚动/分页复用不依赖热重载。

4 个迁移场景的 .meta 与迁移前 Git 版本一致，GUID 未变化，EditorBuildSettings 中 FissionDemo 路径已更新。SampleScene 和已有字体资源包含任务开始前的用户修改，未回退这些修改。

## 官方/作者资料（2026-09-14 查阅）

- Unity ScrollRect：https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/script-ScrollRect.html
- Unity ListView：https://docs.unity3d.com/6000.0/Documentation/Manual/UIE-uxml-element-ListView.html
- LoopScrollRect 作者仓库：https://github.com/qiankanglai/LoopScrollRect
- EnhancedScroller 发布页：https://assetstore.unity.com/packages/tools/gui/enhancedscroller-36378
- OSA 作者文档入口：https://forbiddenbyte.com/blog/
