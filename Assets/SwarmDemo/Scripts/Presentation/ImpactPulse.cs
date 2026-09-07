using UnityEngine;

namespace SwarmDemo
{
    public sealed class ImpactPulse : MonoBehaviour
    {
        SpriteRenderer visual;
        Color tint;
        float age;
        float size;
        public void Initialize(SpriteRenderer renderer, Color color, float scale)
        {
            visual = renderer;
            tint = color;
            size = scale;
        }

        void Update()
        {
            age += Time.deltaTime;
            transform.localScale = Vector3.one * size * (.3f + age * 3);
            visual.color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(1 - age * 4));
            if (age >= .25f)
            {
                Destroy(gameObject);
            }
        }
    }
}
