# 子弹模块阅读指南

所有类、结构体、接口、枚举都独立成文件；保持原命名空间 `SwarmDemo`。
可变运行状态不保存在 ScriptableObject 或共享效果对象中。

## 从一次开火读起

```text
WeaponController：冷却结束、选目标
  → WeaponState.Snapshot：本次攻击只读参数
  → ShotPattern：每颗子弹的初始方向
  → SpawnRequest：位置 + 方向 + 快照 + 排除目标
  → ProjectileSpawner：统一生成入口
  → ProjectilePool.Rent：租借对象
  → Projectile.Launch：重置运行状态与表现
```

武器一次开火创建一份只读快照，多个子弹可共享该快照；每颗子弹有独立的 `ProjectileState`。
`ProjectilePool` 不知道伤害、轨迹或分裂规则。重复 Release 不会重复归还或破坏计数。

## 文件职责

以下路径相对 `Scripts/Projectiles/`：

| 目录 | 文件 | 职责 |
| --- | --- | --- |
| Data | ProjectileDefinition.cs | 编辑器基础配置 |
| Data | ProjectileContext.cs | 不可修改的本次攻击快照：发射者、阵营、伤害、速度、寿命、距离、效果参数、表现参数 |
| Data | SpawnRequest.cs | 一颗子弹的一次生成安排 |
| Data | CombatTeam.cs | 阵营枚举 |
| Runtime | Projectile.cs | 组织生命周期，调用各模块，统一 Release |
| Runtime | ProjectileState.cs | 位置、初始方向、当前方向、年龄、累计距离、剩余穿透、命中集合和分裂标记 |
| Runtime | ProjectileReleaseReason.cs | 命中耗尽 / 超时 / 距离耗尽 / 清场 |
| Spawning | ProjectileSpawner.cs | 参数检查、租借、注入模块、初始化 |
| Trajectories | TrajectoryTemplate.cs | 可配置的轨迹模板基类 |
| Trajectories | IProjectileTrajectory.cs | 无表现、伤害或生成职责的运动接口 |
| Trajectories | StraightTrajectoryTemplate.cs / StraightTrajectory.cs | 直线配置与运动 |
| Trajectories | SineTrajectoryTemplate.cs / SineTrajectory.cs | 正弦配置与运动，只读振幅与频率快照 |
| Collision | ProjectileCollision.cs | 路径与目标圆的相交检测、按命中时间排序 |
| Collision | ProjectileContact.cs | 候选目标与路径命中比例 |
| Hits | HitContext.cs | 目标、命中点、命中方向、攻击快照 |
| Hits | DamageResult.cs | 实际扣除生命值与是否击杀 |
| Hits | HitResolver.cs | 命中过滤、伤害、效果调用、穿透消耗 |
| Effects | IProjectileEffect.cs | OnHit / OnKill / OnExpire 扩展接口 |
| Effects | SplitOnHit.cs | 分裂触发和子弹继承规则，向生成器提出请求 |
| Effects | FollowUpOnHit.cs | 每次原始命中后生成追击弹，独立的伤害/数量快照，不递归 |
| Effects | FollowUpTargetFinder.cs | 从命中点寻找可达范围内最近的其他敌人，排除同阵营与死亡目标 |
| Presentation | ProjectileView.cs | 精灵、拖尾、朝向、生成和回收表现；命中表现预留入口 |

## 每一步飞行

```text
Projectile.Tick
  → 轨迹计算下一位置
  → 按剩余累计距离截断路径
  → 检测路径内候选目标
  → HitResolver：过滤 → 伤害 → OnHit → 必要时 OnKill → 穿透判断
  → 更新位置、累计距离、年龄，通知 View
  → 必要时 Release(reason)
```

每次 Tick 以最多 1/120 秒的小步逼近曲线，碰撞和累计距离使用相同线段。
正弦轨迹的 Speed 表示主方向推进速度，因此实际曲线速度可能更大；距离上限按实际累计路径计算。
这是固定精度的曲线近似，极高频率轨迹需进一步控制步长或提供专门的路径细分。

## 分裂规则

`SplitOnHit` 只在原始子弹的首次命中触发一次，标记存入该子弹的 State。
新快照继承来源、阵营、速度、寿命、距离上限、轨迹和精灵；伤害为父弹 50%。
子弹不继承穿透和分裂能力，代数 +1；方向相对命中瞬间的切线方向偏转。
新 SpawnRequest 排除触发分裂的目标，避免出生时再次命中同一个敌人。
每颗子弹重新起算轨迹相位、寿命和累计距离。

## 命中追击

`WeaponState.FollowUpCount` 与 `FollowUpPower` 分别来自两种强化，追击伤害 = 7 × (1 + 0.5 × 伤害等级)。
生成原始子弹时，数量和伤害被复制进 ProjectileContext，升级不会改变已经飞出的子弹。
原始子弹每次有效命中都调用 FollowUpOnHit；可以与首次命中的分裂同时触发，穿透命中也会触发。
每批所有子弹朝命中时最近的其他敌人直线发射；不是持续追踪，也不是自动分配给不同敌人。
搜索距离为 min(子弹最大距离, 速度 × 寿命)。无目标时不生成，命中点与目标重合时使用父弹方向。
追击弹继承来源、阵营、速度、寿命、距离和精灵，使用独立追击伤害与直线轨迹；不继承穿透、分裂或追击。
FollowUpOnHit 和 SplitOnHit 均只接受 Generation = 0，所以次级子弹不会互相引起无限连锁。

## 配置与扩展

1. 换速度或距离：改 StarterProjectile，不影响武器的目标搜索射程。
2. 加一种轨迹：新建 TrajectoryTemplate 子类及对应 IProjectileTrajectory 实现；只读参数在模板创建快照时复制。
3. 加命中/击杀/到期效果：独立实现 IProjectileEffect，在 ProjectileSpawner 的效果组装处加入实例。
4. 加动画或拖尾：改 ProjectileView；不要在表现层扣血或决定子弹结束。
5. 新发射来源：构建 SpawnRequest，调用 ProjectileSpawner.Spawn。

OnExpire 只在寿命或距离耗尽时触发，命中回收和清场不会触发。OnDestroy 不承担游戏效果。
目标自身的受击与死亡表现仍由 EnemyAgent 处理，飞弹的表现由 ProjectileView 处理。

当前效果集合在代码中组装，穿透仍是命中结算的内置规则；尚未做通用技能编辑器。
当前碰撞目标集合仅包含 EnemyAgent，阵营字段用于过滤同阵营，尚未实现敌方子弹击中玩家的完整接入。
