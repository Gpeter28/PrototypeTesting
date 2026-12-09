# 基础设施与技术实验

[系统索引](index.md) · [项目架构](../../ARCHITECTURE.md)

## EventSystem

**强类型事件**。发布时按事件类型分发到订阅者。调用者可以按订阅或 owner 清理，分发使用监听快照。主版、departed 和 Old 有不同接口。

[源码入口](../../Assets/Scripts/System/EventSystem/Runtime/EventSystem.cs) · [主版演示](../../Assets/Scenes/EventSystemDemo.unity) · [departed 演示](../../Assets/Scenes/EventSystemDemoDeparted.unity) · [三版接口与 Old 验证](../../Assets/Scripts/System/EventSystem/README.md)

## SettingsSystem

**本地设置保存**。按作用域和设置键读取、写入 PlayerPrefs 的类型值。`SoundSettings` 提供共用静音，钓场由 `LegacyFishingSettings` 处理旧数据兼容。

[源码入口](../../Assets/System/SettingsSystem/SettingsStore.cs) · [验证入口](../../Assets/System/SettingsSystem/TestCode/Editor/SettingsStoreChecks.cs) · [模块说明](../../Assets/System/SettingsSystem/README.md)

## JsonStorageSystem

**JSON 存储**。纯数据序列化为 UTF-8 JSON，写入临时文件再替换目标。调用方检查读写结果，并负责 DTO 版本和恢复策略。

[源码入口](../../Assets/Scripts/System/JsonStorageSystem/Runtime/JsonStorage.cs) · [调用示例](../../Assets/System/SpaceIncremental/Runtime/Domain/SpaceSaveRepository.cs)

## AudioSystem

**音频管理**。宿主接收音频事件，管理器协调共享加载、通道和声音句柄。Unity 后端复用 AudioSource，音乐和语音分别处理交叉淡化和优先级。

[源码入口](../../Assets/System/AudioSystem/Runtime/AudioManager.cs) · [演示场景](../../Assets/System/AudioSystem/TestCode/AudioSystemDemo.unity) · [模块说明](../../Assets/System/AudioSystem/README.md)

## BuildingSystem

**3D 建造沙盒**。轮盘选部件，控制器根据命中表面和网格生成预览。确认后检查吸附、占用和支撑，再更新建造记录。地图支持撤销、重做和 JSON 存取。

[源码入口](../../Assets/System/BuildingSystem/Runtime/BuildingController.cs) · [演示场景](../../Assets/System/BuildingSystem/TestCode/BuildingSandbox.unity) · [模块说明](../../Assets/System/BuildingSystem/README.md)

## FogOfWarSystem

**2.5D 战争迷雾**。汇总各视野源，按平面或高度遮挡计算格子的当前可见性并保留已探索状态。小地图与遮罩读取逻辑可见性。

[源码入口](../../Assets/System/FogOfWarSystem/Runtime/FogWorld.cs) · [平面遮挡场景](../../Assets/System/FogOfWarSystem/TestCode/FogFlatDemo.unity) · [高度遮挡场景](../../Assets/System/FogOfWarSystem/TestCode/FogHeightDemo.unity) · [模块说明](../../Assets/System/FogOfWarSystem/TestCode/CodeWalkthrough.md)

## ECSExample

**ECS 移动方块**。实体持有位置、速度和可选 FastTag。移动系统按组件查询更新位置，演示观察速度变化与标签增删造成的 Archetype、Chunk 变化。

[源码入口](../../Assets/System/ECSExample/Runtime/EcsMovementSystem.cs) · [演示场景](../../Assets/System/ECSExample/TestCode/EcsExample.unity) · [模块说明](../../Assets/System/ECSExample/README.md)

## InventoryStorageSystem

**格子背包存储对比**。用相同的格子放置、移除、首空位和占用查询比较位图、二维布尔和物品 ID 三种存储实现。关注正确性以及不同布局和操作下的耗时。

编辑器验证和基准入口位于 `Tools > Peter28 > Inventory Storage`，分别为 `Verify Correctness` 和 `Run Benchmark`。

[源码入口](../../Assets/System/InventoryStorageSystem/Runtime/BitInventoryGrid.cs) · [历史结果](../../Assets/System/InventoryStorageSystem/TestCode/Results/Results.md) · [模块说明](../../Assets/System/InventoryStorageSystem/README.md)
