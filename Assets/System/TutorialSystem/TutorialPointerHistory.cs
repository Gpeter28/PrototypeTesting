using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Peter28.System.TutorialSystem
{
    internal sealed class TutorialPointerHistory : IDisposable
    {
        private readonly Dictionary<ButtonControl, List<string>> origins = new Dictionary<ButtonControl, List<string>>();
        private readonly TutorialGuide guide;
        private readonly InputAction presses;

        internal TutorialPointerHistory(TutorialGuide guide)
        {
            this.guide = guide;
            presses = new InputAction("Tutorial pointer presses", InputActionType.PassThrough);
            presses.AddBinding("<Mouse>/leftButton");
            presses.AddBinding("<Mouse>/rightButton");
            presses.AddBinding("<Mouse>/middleButton");
            presses.AddBinding("<Pen>/tip");
            presses.AddBinding("<Touchscreen>/primaryTouch/press");
            presses.AddBinding("<Touchscreen>/touch*/press");
            presses.performed += OnPress;
            presses.Enable();
        }

        // Capture the position for this input event, before a later move in the same frame.
        private void OnPress(InputAction.CallbackContext context)
        {
            if (!(context.control is ButtonControl button) || !button.isPressed)
            {
                return;
            }
            Vector2 position = button.parent is TouchControl touch
                ? touch.position.ReadValue()
                : ((Pointer)button.device).position.ReadValue();
            if (!origins.TryGetValue(button, out List<string> actions))
            {
                actions = new List<string>();
                origins.Add(button, actions);
            }
            guide.GetPointerActions(position, actions);
        }

        internal bool Allows(string action, ButtonControl button)
        {
            if (button == null || (!button.isPressed && !button.wasReleasedThisFrame))
            {
                return true;
            }
            return origins.TryGetValue(button, out List<string> actions) && actions.Contains(action);
        }

        internal bool AllowsCurrent(string action)
        {
            Mouse mouse = Mouse.current;
            return (mouse == null || (Allows(action, mouse.leftButton) && Allows(action, mouse.rightButton) && Allows(action, mouse.middleButton)))
                && Allows(action, Pen.current?.tip)
                && Allows(action, Touchscreen.current?.primaryTouch.press);
        }

        internal void Clear()
        {
            origins.Clear();
        }

        public void Dispose()
        {
            presses.performed -= OnPress;
            presses.Dispose();
        }
    }
}
