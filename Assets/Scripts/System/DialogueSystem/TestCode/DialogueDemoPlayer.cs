using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Peter28.System.DialogueSystem
{
    public sealed class DialogueDemoPlayer : MonoBehaviour
    {
        private void Update()
        {
            Vector3 movement = Vector3.zero;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null)
            {
                return;
            }
            movement.x = (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f);
            movement.z = (Keyboard.current.wKey.isPressed ? 1f : 0f) - (Keyboard.current.sKey.isPressed ? 1f : 0f);
#else
            movement.x = Input.GetAxisRaw("Horizontal");
            movement.z = Input.GetAxisRaw("Vertical");
#endif
            transform.position += movement.normalized * (3f * Time.deltaTime);
        }
    }
}
