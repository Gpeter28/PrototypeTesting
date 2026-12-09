using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingHookView : MonoBehaviour
    {
        public LineRenderer FishingLine;
        public LineRenderer RadiusRing;
        public Transform Lure;
        public Vector3 RodTip = new Vector3(-5.3f, 7.2f, 0f);
        private readonly Vector3[] circle = new Vector3[65];
        private readonly Vector3[] rope = new Vector3[22];
        private readonly Vector3[] targetCircle = new Vector3[33];
        private LineRenderer targetRing;
        private Vector3 lureScale;
        private bool hasLureScale;
        private float catchPulse;

        private void Start()
        {
            CaptureLureScale();
            GameObject marker = new GameObject("Target focus");
            marker.transform.SetParent(transform, false);
            targetRing = marker.AddComponent<LineRenderer>();
            targetRing.sharedMaterial = RadiusRing.sharedMaterial;
            targetRing.useWorldSpace = true;
            targetRing.widthMultiplier = 0.035f;
            targetRing.sortingOrder = RadiusRing.sortingOrder + 1;
            targetRing.positionCount = targetCircle.Length;
            targetRing.enabled = false;
        }

        public void PlayCatchFeedback()
        {
            catchPulse = Time.time + 0.24f;
        }

        public void ShowTarget(FishingFishView target, bool attracting)
        {
            if (targetRing == null)
            {
                return;
            }
            targetRing.enabled = target != null && target.Available;
            if (!targetRing.enabled)
            {
                return;
            }
            float radius = Mathf.Max(0.42f, target.Body.bounds.extents.x + 0.13f);
            for (int i = 0; i < targetCircle.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / (targetCircle.Length - 1);
                targetCircle[i] = target.transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            }
            targetRing.SetPositions(targetCircle);
            Color color = attracting ? new Color(1f, 0.83f, 0.42f, 0.95f) : new Color(0.63f, 0.9f, 0.86f, 0.65f);
            targetRing.startColor = color;
            targetRing.endColor = color;
        }

        public void Refresh(float radius, bool attracting, bool visible)
        {
            CaptureLureScale();
            float remaining = Mathf.Clamp(catchPulse - Time.time, 0f, 0.24f);
            Lure.localScale = lureScale * (1f + Mathf.Sin(remaining / 0.24f * Mathf.PI) * 0.28f);
            Lure.gameObject.SetActive(visible);
            FishingLine.enabled = visible;
            RadiusRing.enabled = visible;
            if (!visible)
            {
                return;
            }
            for (int i = 0; i < rope.Length; i++)
            {
                float t = i / (rope.Length - 1f);
                Vector3 position = Vector3.Lerp(RodTip, transform.position, t);
                position.x += Mathf.Sin(t * Mathf.PI) * Mathf.Sin(Time.time * 1.8f) * 0.12f;
                rope[i] = position;
            }
            FishingLine.positionCount = rope.Length;
            FishingLine.SetPositions(rope);
            float pulse = attracting ? 1f + Mathf.Sin(Time.time * 5f) * 0.025f : 1f;
            for (int i = 0; i < circle.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / (circle.Length - 1);
                circle[i] = transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius * pulse;
            }
            RadiusRing.positionCount = circle.Length;
            RadiusRing.SetPositions(circle);
            Color color = attracting ? new Color(1f, 0.84f, 0.47f, 0.9f) : new Color(0.62f, 0.9f, 0.87f, 0.32f);
            RadiusRing.startColor = color;
            RadiusRing.endColor = color;
            Lure.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 4f) * 9f);
        }

        private void CaptureLureScale()
        {
            if (!hasLureScale)
            {
                lureScale = Lure.localScale;
                hasLureScale = true;
            }
        }
    }
}
