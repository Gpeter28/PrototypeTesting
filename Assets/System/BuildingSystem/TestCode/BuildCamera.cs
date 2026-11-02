using UnityEngine;
using UnityEngine.InputSystem;

namespace Peter28.System.BuildingSystem
{
    public sealed class BuildCamera : MonoBehaviour
    {
        public BuildingController Controller;
        private Vector3 focus = Vector3.zero;
        private float yaw = 38f;
        private float pitch = 48f;
        private float distance = 37f;

        private void LateUpdate()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard == null || mouse == null || Controller.MenuOpen)
            {
                return;
            }
            if (keyboard.homeKey.wasPressedThisFrame)
            {
                focus = Vector3.zero;
                yaw = 38f;
                pitch = 48f;
                distance = 37f;
            }
            Vector3 direction = Vector3.zero;
            if (keyboard.wKey.isPressed)
            {
                direction += Vector3.forward;
            }
            if (keyboard.sKey.isPressed)
            {
                direction += Vector3.back;
            }
            if (keyboard.aKey.isPressed)
            {
                direction += Vector3.left;
            }
            if (keyboard.dKey.isPressed)
            {
                direction += Vector3.right;
            }
            focus += Quaternion.Euler(0f, yaw, 0f) * direction.normalized * Time.unscaledDeltaTime * 14f;
            focus.x = Mathf.Clamp(focus.x, -22f, 22f);
            focus.z = Mathf.Clamp(focus.z, -22f, 22f);
            if (mouse.middleButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * 0.2f;
                pitch = Mathf.Clamp(pitch - delta.y * 0.15f, 22f, 78f);
            }
            distance = Mathf.Clamp(distance - mouse.scroll.ReadValue().y * 0.018f, 12f, 65f);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
        }
    }
}
