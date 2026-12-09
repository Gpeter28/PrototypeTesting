# Unity 界面与交互

[文档索引](index.md) · [玩法原型](product-specs/index.md) · [界面系统](systems/interaction.md#uilayoutsystem)

| 场景或功能 | 界面入口 | 要跟踪的状态 |
| --- | --- | --- |
| 石誓城 | [DemoHud](../Assets/Scripts/Games/Prototype/SwarmDemo/Scripts/DemoHud.cs) · [TownHud](../Assets/Scripts/Games/Prototype/SwarmDemo/Scripts/Presentation/TownHud.cs) | 开局、战斗、选卡、暂停、进城与结算。 |
| 潮汐钓场 | [FishingTownHud](../Assets/Scripts/Games/Prototype/FishingDemo/Runtime/FishingTownHud.cs) · [FishingHud](../Assets/Scripts/Games/Prototype/FishingDemo/Runtime/FishingHud.cs) · [UI Toolkit 工坊](../Assets/Scripts/Games/Prototype/FishingDemo/Runtime/FishingUpgradeScreen.cs) | 小镇、工坊、水下与结算。关闭工坊回到原处。 |
| Orbit Rogue | [OrbitHud](../Assets/System/OrbitRogue/Runtime/OrbitHud.cs) | 波次、生命、波间强化和结束。 |
| VECTOR 竞技场 | [FpsHud](../Assets/System/FPSSystem/TestCode/FpsHud.cs) | 波次、生命、弹药、暂停与光标控制。 |
| 星际打捞 | [SpaceHud](../Assets/System/SpaceIncremental/Runtime/SpaceHud.cs) | UI Toolkit 展示会话状态，启用时订阅并刷新，禁用时解绑。 |
| 沉没地窟 | [DungeonHud](../Assets/System/DungeonPrototype/Runtime/DungeonHud.cs) | uGUI 显示房间目标、生命、技能冷却、奖励与重开。 |

## 界面接入

- 修改显示、遮盖和返回行为时，从 [UILayoutManager](../Assets/System/UILayoutSystem/UILayoutManager.cs) 查窗口注册、显示状态和栈顶关闭。它支持 GameObject、Canvas 和 VisualElement。
- 修改教程中的点击和快捷键时，检查 uGUI 射线、UI Toolkit 面板以及玩法脚本直接读取输入的路径。[TutorialSystem](systems/interaction.md#tutorialsystem)
- 调整编辑器界面时，从对应模块进入。[技能编辑器](systems/combat-and-growth.md#skillsystem) · [升级图编辑与显示](systems/combat-and-growth.md#upgradetreesystem) · [演出时间轴](systems/interaction.md#cinematicsystem) · [长列表回收](systems/interaction.md#loopscrollsystem)
