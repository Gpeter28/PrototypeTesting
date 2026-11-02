using UnityEngine;

namespace Peter28.System.BuildingSystem
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BuildRadialGraphic : UnityEngine.UI.MaskableGraphic
    {
        public int Highlighted = -1;

        public void SetHighlight(int index)
        {
            if (Highlighted == index)
            {
                return;
            }
            Highlighted = index;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper helper)
        {
            helper.Clear();
            for (int sector = 0; sector < 4; sector++)
            {
                Color fill = sector == Highlighted ? new Color(0.08f, 0.73f, 0.61f, 0.98f) : new Color(0.045f, 0.08f, 0.11f, 0.96f);
                for (int step = 0; step < 32; step++)
                {
                    float angleA = (sector * 90f + 3f + step * 84f / 32f) * Mathf.Deg2Rad;
                    float angleB = (sector * 90f + 3f + (step + 1) * 84f / 32f) * Mathf.Deg2Rad;
                    int offset = helper.currentVertCount;
                    helper.AddVert(Polar(angleA, 85f), fill, Vector2.zero);
                    helper.AddVert(Polar(angleA, 212f), fill, Vector2.zero);
                    helper.AddVert(Polar(angleB, 212f), fill, Vector2.zero);
                    helper.AddVert(Polar(angleB, 85f), fill, Vector2.zero);
                    helper.AddTriangle(offset, offset + 1, offset + 2);
                    helper.AddTriangle(offset, offset + 2, offset + 3);
                }
            }
        }

        private Vector3 Polar(float angle, float radius)
        {
            return new Vector3(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius, 0f);
        }
    }
}
