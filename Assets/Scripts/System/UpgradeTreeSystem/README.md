# 可编辑的放射状升级树

游戏和策划编辑器读取同一份 `UpgradeTreeAsset`。位置决定显示布局，前置关系决定连线与解锁，不依赖节点数组顺序。

## 策划操作

1. 退出 Play Mode，双击 `Assets/Scripts/Games/Prototype/FishingDemo/TestCode/Data/FishingUpgradeTree.asset`，或使用菜单 `Tools > Peter28 > Fishing > 安装或打开节点升级树`。已有配置不会被覆盖。
2. 左键拖节点调整位置，Shift 对齐 20 单位网格。拖空白处或中键平移，滚轮缩放，点击「全图」居中。
3. 点击节点，在右侧设置名称、说明、文字或 Sprite 图标、坐标、价格倍率、最高等级、效果和解锁条件。
4. 「+ 后继」自动创建新节点，并添加当前节点为前置。「+ 节点」创建独立节点。「连接 →」将当前节点作为前置，再点击目标后继。
5. 修改和拖动结束后自动保存，也支持 Ctrl+S。Ctrl+Z 撤销，Ctrl+Y 重做（或 Unity Edit 菜单的 Redo）。钓鱼运行时在小镇工坊附近按 E 打开成长图，或按 U 自动走到工坊。

节点 ID 自动生成且只读，改名、移动、重排不会丢失存档等级。复制整个树仍保留 ID，因此会沿用对应进度；需要独立进度时应使用独立存档。

## 解锁条件

购买要求：**未满级 + 足够金币 + 前置组满足 + 附加条件组满足**。钓鱼示例在小镇工坊购买，钓鱼期间禁止购买。

| 条件 | 配置方式 |
| --- | --- |
| 前置节点 | 下拉选择节点，再填所需等级；All 要求全部，Any 要求任一个 |
| StoryChapter | `Amount` 填需要到达的章节数 |
| StoryFlag | `Key` 填剧情标记，例如 `lighthouse_letter_read`；`Label` 为显示名称 |
| Counter | `Key` 为计数器，`Amount` 为门槛；`Label` 为显示名称 |

附加条件也可选 All / Any。两个条件组之间始终为 AND，空组视为满足。当前不支持任意嵌套的布尔表达式。

钓鱼示例提供 `total_fish`（累计鱼数）、`completed_trips`（结束轮数）、`best_haul`（单轮最高价值）三个计数器，在结算时更新。

剧情事件调用 `FishingGame.ReachStoryChapter(int)`、`CompleteStoryFlag(string)`，会立即保存进度。自定义计数器通过 `Progress.UpgradeState.SetCounter(key, value)` 设置，然后调用 `Progress.Save()`。

中心节点设为「初始拥有」，不收费且直接满级，不可同时配置解锁条件。没有前置的普通节点不会自动连接到中心，可用于独立入口。

## 效果与价格

`Effects` 支持多条效果，按已购买等级相加。以下键由钓鱼原型消费，区分大小写；其他键可由后续玩法代码通过 `UpgradeTreeRules.Effect(key)` 读取。

| 属性键 | 每 1 单位的效果 |
| --- | --- |
| efficiency | 每条鱼咬钩耗能乘 0.88 |
| speed | 基础钓鱼速度增加 0.22 倍 |
| radius | 诱鱼半径增加 0.3 米 |
| helpers | 增加 1 位自动钓手，当前场景最多 3 位 |
| energy | 每份鱼饵增加 1 能量，上限 10000 |
| bait | 每轮备用鱼饵增加 1 份，上限 20 |
| population | 水域鱼群容量增加 1 尾，受 `FishingBalance.MaximumFishPopulation` 限制（当前 120，最多 240） |
| restock | 鱼被钓起后的补充速度增加 1 倍；0.25 表示 +25%，最终倍率为 `1 + 总效果`，限制 1–5 倍 |

`helpers`、`bait` 和 `population` 总效果向下取整，建议填整数。首级价格为 `Cost`，之后为 `ceil(Cost × CostGrowth^已购等级)`。倍率按六位小数计算，避免浮点误差使整数价格多算 1。默认倍率 1.6，示例为 1.65。等级上限可设 1–100。

钓鱼示例的鱼群分支为「撒饵聚鱼 → 鱼群迁入 → 丰饶海湾」，「活水循环」从撒饵聚鱼分出。它们使用相同的拖动、追加节点与条件编辑流程；修改效果与条件后，下一次进入 Play 会直接读取配置。鱼群数量不会直接修改鱼价，需搭配捕获速度、范围、能量和自动钓手提高收益。

## 配置检查与验证

底部实时显示重复 ID、缺失前置、循环依赖、无效数值等问题。连线拒绝产生回路。删除前置节点保留下游的缺失引用提示，防止意外放宽条件。修复前，运行时阻止整棵树购买并显示原因。

`Runtime/` 是配置、状态、购买规则和可复用 UITK 画布，不依赖 UnityEditor；`TestCode/Editor/` 是策划窗口、属性面板和验证工具。

- 菜单 `Tools > Peter28 > Upgrade Tree > 验证解锁与存档规则`：ALL/ANY、章节、标记、计数器、价格、上限、稳定 ID、序列化、错误图阻断。
- `VerifyUpgradeTreeEditor`：实际 UITK 拖动、Undo/Redo、追加后继、实际输入框、保存重导入、删除恢复。不同 Editor 更新帧依次调用 `Prepare(source)`、`Drag()`、`UndoDrag()`、`RedoAndAppend()`、`EditFields()`、`VerifyFieldsAndDelete()`、`Finish()`；失败时调用 `Cleanup()` 清理临时副本。
