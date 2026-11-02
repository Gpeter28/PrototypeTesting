using UnityEngine;

namespace Peter28.System.FogOfWarSystem
{
    public sealed class FogRevealer : MonoBehaviour
    {
        [Min(0.1f)] public float Radius = 10f;
        [Min(0f)] public float EyeHeight = 1.65f;

        public Vector3 EyePosition
        {
            get
            {
                return transform.position + Vector3.up * EyeHeight;
            }
        }
    }
}
