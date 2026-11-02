using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    // 实现只能保存只读参数；不得扣血、生成子弹或修改共享模板。
    public interface IProjectileTrajectory
    {
        Vector2 NextPosition(ProjectileContext context, ProjectileState state, float deltaTime);
    }
}
