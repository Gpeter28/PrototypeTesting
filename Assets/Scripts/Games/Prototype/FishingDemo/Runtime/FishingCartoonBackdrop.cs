using UnityEngine;

namespace Peter28.Games.Prototype.FishingDemo
{
    [ExecuteAlways]
    public sealed class FishingCartoonBackdrop : MonoBehaviour
    {
        public Camera WorldCamera;
        public SpriteRenderer Shore;
        public SpriteRenderer Water;
        public FishingHookView PlayerHook;

        private void LateUpdate()
        {
            Fit();
        }

        public void Fit()
        {
            if (WorldCamera == null || Shore == null || Water == null || Shore.sprite == null || Water.sprite == null)
            {
                return;
            }
            float width = WorldCamera.orthographicSize * 2f * WorldCamera.aspect;
            Shore.transform.localPosition = new Vector3(0f, 7.2f, 0f);
            Water.transform.localPosition = new Vector3(0f, -1.8f, 0f);
            Shore.transform.localScale = new Vector3(width / Shore.sprite.bounds.size.x, 3.6f / Shore.sprite.bounds.size.y, 1f);
            Water.transform.localScale = new Vector3(width / Water.sprite.bounds.size.x, 14.4f / Water.sprite.bounds.size.y, 1f);
            if (PlayerHook != null)
            {
                PlayerHook.RodTip = new Vector3((0.367f - 0.5f) * width, 8.08f, 0f);
            }
        }
    }
}
