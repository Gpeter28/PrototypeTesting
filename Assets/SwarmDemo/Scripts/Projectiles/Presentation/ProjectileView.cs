using UnityEngine;

namespace SwarmDemo
{
    public sealed class ProjectileView : MonoBehaviour
    {
        SpriteRenderer body;
        SpriteRenderer tail;
        Sprite fallback;
        public void Initialize(Sprite defaultSprite)
        {
            fallback = defaultSprite;
            body = DemoVisuals.Sprite("Bolt", transform, fallback, Vector2.zero, new Vector2(.38f, .12f), Color.white, 8);
            tail = DemoVisuals.Sprite("Trail", transform, fallback, new Vector2(-.3f, 0), new Vector2(.6f, .055f), Color.white, 7);
        }

        public void OnSpawn(ProjectileContext context)
        {
            body.enabled = tail.enabled = true;
            body.sprite = context.Sprite ? context.Sprite : fallback;
            body.color = context.Tint;
            tail.color = new Color(context.Tint.r, context.Tint.g, context.Tint.b, .25f);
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
