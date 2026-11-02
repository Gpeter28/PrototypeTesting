using UnityEngine;
using UnityEngine.InputSystem;

namespace Peter28.System.FPSSystem
{
    public static class FpsInput
    {
        public static FpsInputFrame Read()
        {
            FpsInputFrame frame = new FpsInputFrame();
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard != null)
            {
                frame.Move.x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                frame.Move.y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
                frame.Move = Vector2.ClampMagnitude(frame.Move, 1f);
                frame.Sprint = keyboard.leftShiftKey.isPressed;
                frame.Crouch = keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed;
                frame.JumpPressed = keyboard.spaceKey.wasPressedThisFrame;
                frame.SlidePressed = keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.cKey.wasPressedThisFrame;
                frame.ReloadPressed = keyboard.rKey.wasPressedThisFrame;
            }
            if (mouse != null)
            {
                frame.Look = mouse.delta.ReadValue();
                frame.Fire = mouse.leftButton.isPressed;
                frame.Aim = mouse.rightButton.isPressed;
            }
            return frame;
        }
    }
}
