using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    public sealed class FishingWorldView : MonoBehaviour
    {
        public const float Waterline = 5.4f;
        public Camera WorldCamera;
        public FishingFishView FishPrefab;
        public FishingHookView PlayerHook;
        public FishingHookView[] HelperHooks;
        public Transform FishRoot;
        public Transform[] Kelp;
        public Transform[] Bubbles;
        public Transform[] Wavelets;
        private Vector3[] kelpScales;

        public Rect SwimBounds
        {
            get
            {
                float halfWidth = Mathf.Min(15f, WorldCamera.orthographicSize * WorldCamera.aspect - 0.8f);
                return Rect.MinMaxRect(-halfWidth, -6.5f, halfWidth, Waterline - 0.8f);
            }
        }

        private void Awake()
        {
            kelpScales = new Vector3[Kelp.Length];
            for (int i = 0; i < Kelp.Length; i++)
            {
                kelpScales[i] = Kelp[i].localScale;
            }
        }

        public Vector3 ScreenToWater(Vector2 screenPosition)
        {
            Vector3 world = WorldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, 10f));
            Rect bounds = SwimBounds;
            world.x = Mathf.Clamp(world.x, bounds.xMin, bounds.xMax);
            world.y = Mathf.Clamp(world.y, bounds.yMin, bounds.yMax);
            world.z = 0f;
            return world;
        }

        private void Update()
        {
            for (int i = 0; i < Kelp.Length; i++)
            {
                Kelp[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.8f + i * 0.7f) * 5f);
                Kelp[i].localScale = kelpScales[i];
            }
            for (int i = 0; i < Bubbles.Length; i++)
            {
                Vector3 position = Bubbles[i].position;
                position.y += Time.deltaTime * (0.2f + i % 4 * 0.07f);
                position.x += Mathf.Sin(Time.time + i) * Time.deltaTime * 0.025f;
                if (position.y > Waterline - 0.2f)
                {
                    position.y = -7.7f;
                }
                Bubbles[i].position = position;
            }
            for (int i = 0; i < Wavelets.Length; i++)
            {
                Vector3 position = Wavelets[i].localPosition;
                position.y = Waterline + Mathf.Sin(Time.time * 1.2f + i) * 0.035f;
                Wavelets[i].localPosition = position;
            }
        }
    }
}
