using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Peter28.System.ECSExample
{
    public static class EcsExampleVerification
    {
        [MenuItem("Tools/ECS Example/Verify ECS Concepts")]
        public static void Verify()
        {
            using (World world = new World("ECS Example Verification"))
            {
                EntityManager manager = world.EntityManager;
                EntityArchetype a = manager.CreateArchetype(typeof(EcsPosition), typeof(EcsVelocity));
                EntityArchetype b = manager.CreateArchetype(typeof(EcsPosition), typeof(EcsVelocity), typeof(FastTag));
                Entity normal = manager.CreateEntity(a);
                Entity fast = manager.CreateEntity(b);
                SetData(manager, normal, 0.1f);
                SetData(manager, fast, 0.2f);

                EcsMovementSystem movement = world.GetOrCreateSystemManaged<EcsMovementSystem>();
                world.SetTime(new TimeData(0.5, 0.5f));
                movement.Update();
                Check(math.abs(manager.GetComponentData<EcsPosition>(normal).Value.x - 0.3f) < 0.0001f,
                    "System 更新了 A 实体");
                Check(math.abs(manager.GetComponentData<EcsPosition>(fast).Value.x - 0.35f) < 0.0001f,
                    "相同查询也更新了 B 实体");

                ArchetypeChunk originalChunk = manager.GetChunk(normal);
                manager.SetComponentData(normal, new EcsVelocity
                {
                    Value = new float2(0.15f, 0)
                });
                Check(originalChunk.Equals(manager.GetChunk(normal)), "只改数据不会迁移 Chunk");
                EcsPosition savedPosition = manager.GetComponentData<EcsPosition>(normal);
                manager.AddComponent<FastTag>(normal);
                Check(manager.GetChunk(normal).Archetype.Equals(b), "添加组件后从 A 进入 B");
                Check(!originalChunk.Equals(manager.GetChunk(normal)), "添加组件后迁移 Chunk");
                Check(math.all(savedPosition.Value == manager.GetComponentData<EcsPosition>(normal).Value),
                    "迁移保留已有组件数据");
                Check(manager.GetComponentData<EcsVelocity>(normal).Value.x == 0.15f,
                    "迁移也保留速度数据");
                manager.RemoveComponent<FastTag>(normal);
                Check(manager.GetChunk(normal).Archetype.Equals(a), "移除组件后回到 A");

                using (EntityQuery query = manager.CreateEntityQuery(new EntityQueryDesc
                {
                    All = new[]
                    {
                        ComponentType.ReadOnly<EcsPosition>(),
                        ComponentType.ReadOnly<EcsVelocity>()
                    },
                    None = new[]
                    {
                        ComponentType.ReadOnly<FastTag>()
                    }
                }))
                {
                    int capacity = manager.GetChunk(normal).Capacity;
                    using (NativeArray<Entity> added = new NativeArray<Entity>(capacity, Allocator.Temp))
                    {
                        manager.CreateEntity(a, added);
                    }

                    Check(query.CalculateEntityCount() == capacity + 1, "查询按组件组合选择实体");
                    Check(query.CalculateChunkCount() >= 2, "超过单块容量会分配更多 Chunk");
                    Debug.Log($"[ECSExample] Chunk capacity={capacity}, entities={query.CalculateEntityCount()}, chunks={query.CalculateChunkCount()}");
                }

                SetData(manager, fast, 0.2f);
                manager.SetComponentData(fast, new EcsPosition
                {
                    Value = new float2(0.98f, 0.5f)
                });
                movement.Update();
                Check(manager.GetComponentData<EcsPosition>(fast).Value.x == 1,
                    "越界位置被限制在演示区域内");
                Check(manager.GetComponentData<EcsVelocity>(fast).Value.x < 0, "边界反转速度");
            }

            Debug.Log("[ECSExample] All ECS concept checks passed.");
        }

        private static void SetData(EntityManager manager, Entity entity, float speed)
        {
            manager.SetComponentData(entity, new EcsPosition
            {
                Value = new float2(0.25f, 0.5f)
            });
            manager.SetComponentData(entity, new EcsVelocity
            {
                Value = new float2(speed, 0)
            });
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new global::System.InvalidOperationException($"[ECSExample] 验证失败：{message}");
            }

            Debug.Log($"[ECSExample] PASS: {message}");
        }
    }
}
