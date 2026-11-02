using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo
{
    public sealed class BattlefieldLayout : MonoBehaviour
    {
        public Rect playerBounds = new Rect(-9.7f, -7.4f, 26.4f, 14.8f);
        public Transform playerStart;

        public Vector2 ClampPlayer(Vector2 position)
        {
            return new Vector2(Mathf.Clamp(position.x, playerBounds.xMin, playerBounds.xMax),
                Mathf.Clamp(position.y, playerBounds.yMin, playerBounds.yMax));
        }

        public Vector2 ClampEnemy(Vector2 position, float radius)
        {
            position.x = Mathf.Max(playerBounds.xMin + radius, position.x);
            return position;
        }

        public Vector2 SpawnPosition()
        {
            int edge = Random.Range(0, 3);
            if (edge == 0)
            {
                return new Vector2(18.4f, Random.Range(-7.2f, 7.2f));
            }
            float y = edge == 1 ? 9.4f : -9.4f;
            return new Vector2(Random.Range(-8.5f, 18), y);
        }
    }
}
