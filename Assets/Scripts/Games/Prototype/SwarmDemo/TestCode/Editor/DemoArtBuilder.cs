using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class DemoArtBuilder
    {
        public static readonly Color Cyan = new Color(.25f, .95f, .86f);
        public static readonly Color Orange = new Color(1, .39f, .25f);
        public static SpriteRenderer Sprite(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 scale, Color color, int order = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        public static void Arena(Transform parent, Sprite square, Sprite ring)
        {
            Sprite("Floor", parent, square, Vector2.zero, Vector2.one * 61, new Color(.025f, .055f, .075f), -20);
            for (int i = -30; i <= 30; i += 2)
            {
                var color = new Color(.07f, .13f, .16f);
                Sprite("Grid H", parent, square, new Vector2(0, i), new Vector2(60, .018f), color, -19);
                Sprite("Grid V", parent, square, new Vector2(i, 0), new Vector2(.018f, 60), color, -19);
            }

            Sprite("Core perimeter", parent, ring, Vector2.zero, Vector2.one * 8, new Color(.07f, .19f, .21f), -18);
            Sprite("Core perimeter inner", parent, ring, Vector2.zero, Vector2.one * 7.7f, new Color(.05f, .12f, .15f), -18);
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = ShotPattern.Rotate(Vector2.up * 30, i * 90);
                Sprite("Arena boundary", parent, square, p, i % 2 == 0 ? new Vector2(60, .12f) : new Vector2(.12f, 60), new Color(.18f, .43f, .43f), -17);
            }
        }
    }
}

