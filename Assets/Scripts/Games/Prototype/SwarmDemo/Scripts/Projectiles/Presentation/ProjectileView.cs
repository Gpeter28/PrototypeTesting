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
        private DemoGame game;

        public void Initialize(DemoGame owner = null)
        {
            game = owner;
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

        public void OnImpact(HitContext hit)
        {
            if (game && game.Feedback && hit.Attack.BlastRadius <= 0f)
            {
                game.Feedback.ArrowImpact(hit.Position, hit.Direction);
            }
        }

        public void OnRelease(ProjectileReleaseReason reason)
        {
            body.enabled = tail.enabled = false;
        }
    }
}
