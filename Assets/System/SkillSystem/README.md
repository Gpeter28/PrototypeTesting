# 技能编辑系统

在 Unity 选择 `Tools > Peter28 > Skills > Skill Editor`，或在 Project 中双击一个技能资产。技能资产定义攻击时间与范围，同一份资产可以交给 2D 或 3D 的施法者。

## 做一招两段攻击

1. 点击「新建技能」，选择保存位置，设为 30 帧/秒、20 帧。第 0 帧是起招时刻。
2. 在帧尺选第 4 帧，点「在当前帧添加命中」，填伤害 10、半径 0.85。在第 12 帧再加一次命中，填伤害 18、半径 1.3。每个标记都能设局部偏移，也可以在同一帧安排多次打击。
3. 在「画面与命中范围预览」选择 2D 或 3D，拖动帧尺或点「上一帧」「下一帧」。橙色范围显示当前帧的判定。配置动画片段和骨骼或精灵层级匹配的 Prefab 后，可同时观看招式姿态。
4. 点击「保存」。项目中的 [双段攻击](TestCode/Skills/TwinStrike.asset) 已配好两个命中帧和一段动画。把 [AllyGeneral](../../SwarmDemo/Prefabs/AllyGeneral.prefab) 拖入预览模型栏，即可看见武器两次挥出。

## 游戏里的实例

| 原型 | 攻击入口 | 资产与默认效果 |
| --- | --- | --- |
| [石誓城](../../Scenes/FissionDemo.unity) · 2D | 解锁将军营地，将军在敌人接近后自动落锤 | [CitadelHammer](TestCode/Skills/CitadelHammer.asset)，第 6 帧（0.20 秒）在将军前方判定半径 1.6 的圆，造成 30 伤害 |
| [Orbit Rogue](../OrbitRogue/TestCode/OrbitRogue.unity) · 3D | 面向敌人，按住鼠标左键近战 | [OrbitSlash](TestCode/Skills/OrbitSlash.asset)，第 3 帧（0.10 秒）在角色前方判定半径 1.45 的球，基础伤害 25，攻击升级每击另加 12 |

## 接入角色

- 给攻击者添加 `SkillCaster`，填入 `Skill`，选择 `Space` 为 `TwoD` 或 `ThreeD`。使用 `TargetLayers` 限定目标层，用 `IncludeTriggers` 选择是否命中触发器。
- 在输入或 AI 出手处调用无参 `Cast()`，使用 `Origin` 的位置和朝向，留空时使用攻击者自身。也可调用 `Cast(skill, worldRotation)` 指定本次朝向。攻击中原点跟随角色移动，朝向锁定在起招时。偏移和半径以世界单位计。2D 使用 XY 平面，3D 支持 XYZ 偏移。
- 在目标上放置实现 `ISkillHitReceiver` 的组件，在同一对象或其子对象上放对应维度的 Collider。接收者在 `ReceiveSkillHit` 中处理阵营、护甲、扣血和受击表现。每个标记对同一接收者只结算一次。跨过多个标记时按顺序补判。
- 需要随招播放动画时，使用非 Legacy 的 `AnimationClip`，并给 `AnimationTarget` 指定 Animator，也可将 Animator 放在施法者自身。编辑器按技能帧率采样，运行时与判伤使用同一个时钟。
- 需要暂停战斗时，可像两个原型一样启用 `ManualTick`，只在战斗进行时调用 `Tick(deltaSeconds)`。调用 `Cancel()` 或禁用施法者会取消余下的命中。监听 `HitFrameReached` 可以在挥击位置生成刀光、冲击环或音效。

## 演出对齐与验证

在 `Peter28 > Cinematic > Cinematic Board` 绑定演出和导演，展开「技能命中帧对齐」，选技能、填写起招秒数，再选一个命中帧。游标跳到起招时间加帧号除以帧率，方便对齐镜头或角色位姿。结束预览会恢复场景。[演出流程说明](../../Scripts/System/CinematicSystem/README.md)

`Tools > Peter28 > Skills` 下的 `Verify Authoring` 和 `Verify Hit Frame Timing` 可在编辑模式运行，`Verify Physics Hits (Play)` 在播放模式检查两种物理空间。两个原型的真实攻击回归在 [SkillGameChecks](TestCode/Editor/SkillGameChecks.cs)。
