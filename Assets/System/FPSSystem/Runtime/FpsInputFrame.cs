using UnityEngine;

namespace Peter28.System.FPSSystem
{
    public struct FpsInputFrame
    {
        public Vector2 Move;
        public Vector2 Look;
        public bool Sprint;
        public bool Crouch;
        public bool JumpPressed;
        public bool SlidePressed;
        public bool Fire;
        public bool Aim;
        public bool ReloadPressed;
    }
}
