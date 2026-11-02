using Unity.Entities;

namespace Peter28.System.ECSExample
{
    // 没有字段的标记组件：存在与否影响 Archetype，不需要保存数值。
    public struct FastTag : IComponentData
    {
    }
}
