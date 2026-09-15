# 开源 LoopScrollRect 对象池 Demo

打开 `Assets/Scenes/UIScene.unity`，进入 Play。原先的自写 VirtualInventoryGrid 实验已移除，此处直接使用 `Assets/Scripts/Outer/LoopScrollRect-1.1.5` 的 LoopVerticalScrollRect / LoopHorizontalScrollRect。

## 体验

- Vertical / Horizontal：切换方向。垂直向上拖，水平向左拖；鼠标滚轮垂直向下、水平向上查看后续内容（保留插件的输入方向规则）。
- Item：当前物品编号；Cell：UI 对象的固定编号。滚动后可以看到同一个 Cell 对应不同 Item。
- Clear / Return：清空显示，把格子归还对象池。
- Refill / Rent：重新填充，从池中取出格子，通常不增加 Created。
- Jump to 500：跳转到零基索引 500 附近（Item 0501），开源库可保留前侧缓冲。
- Toggle infinite：切换有限的 1000 项与 totalCount=-1 的无界模式；无界索引取模映射到 1000 条演示数据，支持负索引。

Created 是实际创建的格子数；Idle pool 是空闲池数量；Get / Return 是接口分配、归还次数；Bind 是数据绑定次数。单模板开源库还有首尾临时复用，所以 Bind 增加不一定伴随 Get / Return 增加。统计不包含隐藏模板；对象池保留历史峰值容量。

## 原理

LoopScrollRect 检查可见区边界，维护当前数据索引区间，补充进入范围的行/列并回收离开的行/列。PooledLoopDemo 实现 LoopScrollPrefabSource 和 LoopScrollDataSource：GetObject 从 Stack 取对象，池空才 Instantiate；ReturnObject 禁用对象并放回池；ProvideData 按索引刷新文字与颜色。单模板临时池的节点转移由开源库内部处理。

## 创建菜单

在 Hierarchy 对 Canvas 或其子对象右键：`UI > Vertical Loop Scroll` / `UI > Horizontal Loop Scroll`。主菜单 `GameObject > UI` 下也有相同入口。

创建结果包含开源组件、Viewport/RectMask2D、GridLayoutGroup、ContentSizeFitter、隐藏模板、对象池以及演示控制按钮。无 Canvas 时自动创建 Canvas，并补充 EventSystem。支持 Undo。这是附带可运行数据源的演示控件，接正式业务时替换 ProvideData 中的演示数据即可。

## 验证

Unity 6000.6.0f1 中已验证两个方向的滚动绑定、清空全部回收、重新填充复用、索引跳转、无界取模，以及菜单创建/撤销。一次测试路径中垂直创建 90 个、水平创建 70 个（非固定容量承诺）；未做设备性能基准。

自动验证需先激活目标页并允许后台运行，让 Start 正常执行；VerifyLoopDemo.Main 参数 0/1 分别验证垂直/水平。运行中编辑脚本后请重新进入 Play，演示不实现域重载后的池状态恢复。
