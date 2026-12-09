using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class CitadelWorldBuilder
    {
        private const float MapHeight = 20f;
        private const float MapWidth = MapHeight * 16f / 9f;

        public static GameObject Build()
        {
            var existing = PrefabAuthoring.Load("CitadelWorld");
            if (existing)
            {
                return existing;
            }

            var root = new GameObject("CitadelWorld");
            var field = root.AddComponent<BattlefieldLayout>();
            field.playerStart = Marker(root.transform, "Player start", Vector3.right);
            var visit = root.AddComponent<TownVisitController>();
            PrefabAuthoring.Set(visit, "battleView", Marker(root.transform, "Battle view", new Vector3(0, 0, -10)));
            PrefabAuthoring.Set(visit, "townView", Marker(root.transform, "Town view", new Vector3(-MapWidth, 0, -10)));

            var gateMap = PaintMap(Marker(root.transform, "Battlefield", Vector3.zero), "EastGate");
            var townMap = PaintMap(Marker(root.transform, "Town interior", Vector3.left * MapWidth), "Town");
            PrefabAuthoring.Set(visit, "gateMap", gateMap);
            PrefabAuthoring.Set(visit, "townMap", townMap);

            var entrance = Marker(root.transform, "City gate", new Vector3(-14.59f, -.42f, 0));
            entrance.localScale = new Vector3(.6f, .6f, 1f);
            var gate = entrance.gameObject.AddComponent<CityGate>();
            var area = entrance.gameObject.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(5.4f, 6.5f);
            PrefabAuthoring.Set(gate, "clickArea", area);
            var highlight = Marker(entrance, "Gate emblem", Vector3.zero).gameObject.AddComponent<SpriteRenderer>();
            PaintGateHighlight(highlight);
            PrefabAuthoring.Set(gate, "highlight", highlight);
            return PrefabAuthoring.Save(root, "CitadelWorld");
        }

        public static SpriteRenderer PaintMap(Transform surface, string illustration)
        {
            var sprite = PrefabAuthoring.Sprite("Stonewatch/" + illustration);
            if (!sprite)
            {
                throw new global::System.InvalidOperationException("Missing map sprite: " + illustration);
            }

            var layer = surface.GetComponent<SpriteRenderer>();
            if (!layer)
            {
                layer = surface.gameObject.AddComponent<SpriteRenderer>();
            }
            layer.sprite = sprite;
            layer.sortingOrder = -30;
            surface.localScale = new Vector3(MapWidth / sprite.bounds.size.x, MapHeight / sprite.bounds.size.y, 1f);
            return layer;
        }

        public static void PaintGateHighlight(SpriteRenderer highlight)
        {
            highlight.sprite = PrefabAuthoring.Sprite("Ring");
            highlight.sortingOrder = -14;
            highlight.color = new Color(.92f, .76f, .42f, 0f);
            highlight.transform.localPosition = new Vector3(0f, -1.12f, 0f);
            highlight.transform.localScale = new Vector3(1.8f, .47f, 1f);
        }

        private static Transform Marker(Transform parent, string name, Vector3 position)
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(parent, false);
            marker.localPosition = position;
            return marker;
        }
    }
}
