using UnityEngine;
using UnityEngine.InputSystem;

namespace Peter28.System.OrbitRogue
{
    public sealed class OrbitCamera : MonoBehaviour
    {
        public Transform Target;
        public float Yaw = 35f;
        public float Pitch = 38f;
        public float Distance = 19f;
        private Vector3 focus;

        public Vector3 Forward
        {
            get
            {
                return Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            }
        }

        public Vector3 Right
        {
            get
            {
                return Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;
            }
        }

        private void Start()
        {
            focus = Target.position + Vector3.up;
            ApplyPose();
        }

        private void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    Yaw += delta.x * 0.2f;
                    Pitch = Mathf.Clamp(Pitch - delta.y * 0.12f, 25f, 60f);
                }
                Distance = Mathf.Clamp(Distance - mouse.scroll.ReadValue().y * 0.012f, 11f, 26f);
            }
            if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            {
                Yaw = 35f;
                Pitch = 38f;
                Distance = 19f;
            }
            focus = Vector3.Lerp(focus, Target.position + Vector3.up, 1f - Mathf.Exp(-10f * Time.deltaTime));
            ApplyPose();
        }

        private void ApplyPose()
        {
            transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            transform.position = focus - transform.forward * Distance;
        }
    }
}
