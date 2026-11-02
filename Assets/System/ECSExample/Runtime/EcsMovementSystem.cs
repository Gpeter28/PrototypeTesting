using Unity.Entities;
using Unity.Mathematics;

namespace Peter28.System.ECSExample
{
    // 为了入门先使用主线程查询，不引入 Jobs、Burst 或 Baking。
    public partial class EcsMovementSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            float deltaTime = SystemAPI.Time.DeltaTime;

            // 只要求这两个组件，因此 A 和 B 两种 Archetype 都会被处理。
            foreach (var (position, velocity) in
                SystemAPI.Query<RefRW<EcsPosition>, RefRW<EcsVelocity>>())
            {
                float2 next = position.ValueRO.Value + velocity.ValueRO.Value * deltaTime;
                float2 speed = velocity.ValueRO.Value;

                if (next.x < 0 || next.x > 1)
                {
                    speed.x = -speed.x;
                }

                if (next.y < 0 || next.y > 1)
                {
                    speed.y = -speed.y;
                }

                position.ValueRW.Value = math.clamp(next, 0, 1);
                velocity.ValueRW.Value = speed;
            }
        }
    }
}
