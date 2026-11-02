using UnityEngine;

namespace Peter28.System.FPSSystem
{
    public static class FpsEffects
    {
        public static void Tracer(Vector3 start, Vector3 end, Color color, Material material, float duration = 0.07f)
        {
            if (material == null)
            {
                return;
            }
            GameObject effect = new GameObject("Shot tracer");
            LineRenderer line = effect.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.startWidth = 0.025f;
            line.endWidth = 0.009f;
            line.startColor = color;
            line.endColor = color;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.Destroy(effect, duration);
        }
    }
}
