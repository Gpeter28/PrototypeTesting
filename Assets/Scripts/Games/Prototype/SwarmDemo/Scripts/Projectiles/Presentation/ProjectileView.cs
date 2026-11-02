using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class ProjectileView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer tail;
        Sprite fallback;
        private Color bodyTint;
        private Color trailTint;
        private Vector3 bodySize;
        public void Initialize()
        {
            fallback = body.sprite;
            bodyTint = body.color;
            trailTint = tail.color;
            bodySize = body.transform.localScale;
        }

        public void OnSpawn(ProjectileContext context)
        {
            body.enabled = tail.enabled = true;
            body.sprite = context.Sprite ? context.Sprite : fallback;
            body.color = context.HasTintOverride ? context.Tint : bodyTint;
            body.transform.localScale = context.Size.HasValue ? (Vector3)context.Size.Value : bodySize;
            tail.color = context.HasTintOverride
                ? new Color(context.Tint.r, context.Tint.g, context.Tint.b, trailTint.a) : trailTint;
        }

        public void OnPositionChanged(Vector2 direction)
        {
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        // 命中动画/音效扩展点；现有 Demo 的目标受击表现仍由目标处理。
        public void OnImpact(HitContext hit)
        {
        }

        public void OnRelease(ProjectileReleaseReason reason)
        {
            body.enabled = tail.enabled = false;
        }
    }
}
