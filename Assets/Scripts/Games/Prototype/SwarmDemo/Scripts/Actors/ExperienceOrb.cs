using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class ExperienceOrb : MonoBehaviour
    {
        DemoGame game;
        int value;
        bool attracted;
        public void Initialize(DemoGame owner, int amount)
        {
            game = owner;
            value = amount;
        }

        public void Attract()
        {
            attracted = true;
        }

        void Update()
        {
            if (!game.Running)
            {
                return;
            }

            Vector2 delta = game.Player.Position - (Vector2)transform.position;
            if (delta.sqrMagnitude < 3.5f * 3.5f)
            {
                attracted = true;
            }

            if (attracted)
            {
                transform.position = Vector2.MoveTowards(transform.position, game.Player.Position, 13 * Time.deltaTime);
            }

            if (delta.sqrMagnitude < .4f)
            {
                game.GainExperience(value);
                Destroy(gameObject);
            }
        }
    }
}
