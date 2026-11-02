using UnityEngine;

namespace Peter28.System.OrbitRogue
{
    public sealed class OrbitActorView : MonoBehaviour
    {
        public SpriteRenderer Sprite;
        public Transform Visual;
        public OrbitCamera CameraRig;
        public Vector3 Facing = Vector3.forward;
        public float Speed;
        private float flashUntil;

        public void Flash()
        {
            flashUntil = Time.time + 0.12f;
        }

        private void LateUpdate()
        {
            if (CameraRig == null)
            {
                return;
            }
            Visual.rotation = CameraRig.transform.rotation;
            Visual.localPosition = Vector3.up * (0.85f + Mathf.Sin(Time.time * 13f) * Mathf.Min(Speed, 1f) * 0.055f);
            Sprite.flipX = Vector3.Dot(Facing, CameraRig.Right) < -0.05f;
            Sprite.color = Time.time < flashUntil ? new Color(1f, 0.45f, 0.35f) : Color.white;
        }
    }
}
