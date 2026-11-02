using UnityEngine;

namespace Peter28.System.FogOfWarSystem
{
    public sealed class FogTarget : MonoBehaviour
    {
        public FogWorld World;
        public Vector3 SampleOffset = Vector3.up;
        private Renderer[] visuals;

        private void Awake()
        {
            visuals = GetComponentsInChildren<Renderer>();
        }

        private void LateUpdate()
        {
            if (World == null)
            {
                return;
            }

            bool visible = World.DebugOverview || World.IsTargetVisible(transform.position + SampleOffset);
            foreach (Renderer visual in visuals)
            {
                visual.enabled = visible;
            }
        }
    }
}
