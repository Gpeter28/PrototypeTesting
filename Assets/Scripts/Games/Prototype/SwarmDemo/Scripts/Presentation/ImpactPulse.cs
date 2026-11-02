using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class ImpactPulse : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        Color tint;
        float age;
        float size;
        public void Initialize(Color color, float scale)
        {
            tint = color;
            size = scale;
            age = 0;
            visual.color = color;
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
