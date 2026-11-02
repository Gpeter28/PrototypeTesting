using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class LightningArc : MonoBehaviour
    {
        [SerializeField] private LineRenderer line;
        [SerializeField] private float duration = .18f;
        private DemoGame game;
        private float age;

        public void Initialize(DemoGame owner, Vector2 from, Vector2 to)
        {
            game = owner;
            Vector2 normal = Vector2.Perpendicular((to - from).normalized);
            line.positionCount = 6;
            for (int i = 0; i < 6; i++)
            {
                Vector2 point = Vector2.Lerp(from, to, i / 5f);
                if (i > 0 && i < 5)
                {
                    point += normal * (i % 2 == 0 ? .16f : -.16f);
                }
                line.SetPosition(i, point);
            }
        }

        private void Update()
        {
            if (!game || !game.Running)
            {
                return;
            }
            age += Time.deltaTime;
            if (age >= duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
