using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class CitadelWorldBuilder
    {
        private static readonly Color Stone = new Color(.38f, .40f, .37f);
        private static readonly Color LightStone = new Color(.53f, .54f, .47f);
        private static readonly Color Gold = new Color(.84f, .68f, .35f);
        private static readonly Color Red = new Color(.42f, .12f, .12f);

        public static GameObject Build()
        {
            var existing = PrefabAuthoring.Load("CitadelWorld");
            if (existing)
            {
                return existing;
            }
            var root = new GameObject("CitadelWorld");
            var field = root.AddComponent<BattlefieldLayout>();
            field.playerStart = Marker(root.transform, "Player start", new Vector3(1, 0, 0));
            var visit = root.AddComponent<TownVisitController>();
            PrefabAuthoring.Set(visit, "battleView", Marker(root.transform, "Battle view", new Vector3(0, 0, -10)));
            PrefabAuthoring.Set(visit, "townView", Marker(root.transform, "Town view", new Vector3(-35.55556f, 0, -10)));

            var terrain = Marker(root.transform, "Battlefield", Vector3.zero);
            Box(terrain, "Grass", 4, 0, 29, 24, new Color(.18f, .23f, .17f), -30);
            Box(terrain, "Old road", 3, 0, 30, 3.8f, new Color(.28f, .28f, .21f), -29);
            var random = new global::System.Random(73);
            for (int i = 0; i < 120; i++)
            {
                float x = -9.5f + (float)random.NextDouble() * 28;
                float y = -10 + (float)random.NextDouble() * 20;
                if (Mathf.Abs(y) < 2)
                {
                    Box(terrain, "Road stone", x, y, .25f, .10f, new Color(.39f, .37f, .27f), -28);
                }
                else
                {
                    Box(terrain, "Grass blade", x, y, .045f, .25f, new Color(.27f, .32f, .20f), -28);
                }
            }
            for (int i = 0; i < 7; i++)
            {
                Box(terrain, "North palisade", -8 + i * 4, 8.4f, .18f, 1, new Color(.26f, .20f, .14f), -25);
                Box(terrain, "South palisade", -8 + i * 4, -8.4f, .18f, 1, new Color(.26f, .20f, .14f), -25);
            }
            BuildGate(root.transform);
            BuildTown(root.transform);
            return PrefabAuthoring.Save(root, "CitadelWorld");
        }

        private static void BuildGate(Transform parent)
        {
            var wall = Marker(parent, "City gate", new Vector3(-14.22f, 0, 0));
            Box(wall, "Wall shadow", .28f, -.25f, 7.11f, 23, new Color(.07f, .09f, .075f), -24);
            Box(wall, "Curtain wall", 0, 0, 7.11f, 23, Stone, -23);
            for (int row = -11; row <= 11; row++)
            {
                for (int column = 0; column < 4; column++)
                {
                    float x = -2.7f + column * 1.8f + (row % 2 == 0 ? 0 : .4f);
                    Box(wall, "Ashlar block", x, row, 1.65f, .86f,
                        row % 3 == 0 ? LightStone * .8f : LightStone * .69f, -22);
                }
            }
            Box(wall, "Eastern parapet", 3.25f, 0, .5f, 23, LightStone, -21);
            for (int i = -10; i <= 10; i += 2)
            {
                Box(wall, "Battlement", 3.1f, i, .85f, .8f, Stone, -20);
            }
            Box(wall, "Arch frame", 0, 0, 5.4f, 6.5f, LightStone, -19);
            Box(wall, "Door recess", 0, 0, 4.5f, 5.5f, new Color(.09f, .10f, .08f), -18);
            Box(wall, "Oak gate", 0, 0, 4, 5.05f, new Color(.23f, .15f, .09f), -17);
            for (int i = -2; i <= 2; i++)
            {
                Box(wall, "Iron bars", i * .72f, 0, .10f, 5, new Color(.10f, .11f, .10f), -16);
            }
            Box(wall, "Gate brace top", 0, 1.5f, 4, .16f, Gold * .6f, -15);
            Box(wall, "Gate brace bottom", 0, -1.5f, 4, .16f, Gold * .6f, -15);
            var glow = DemoArtBuilder.Sprite("Gate emblem", wall, PrefabAuthoring.Sprite("Diamond"),
                new Vector2(0, .1f), Vector2.one * 1.0f, Gold, -14);
            Box(wall, "Emblem cross", 0, .1f, .13f, .63f, new Color(.23f, .15f, .09f), -13);
            Box(wall, "Emblem crossbar", 0, .2f, .5f, .13f, new Color(.23f, .15f, .09f), -13);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Box(wall, "Tower", 0, sign * 6.25f, 5.8f, 4.3f, LightStone * .9f, -18);
                Box(wall, "Tower inset", 0, sign * 6.25f, 4.9f, 3.35f, Stone, -17);
                Banner(wall, new Vector2(0, sign * 6.25f), 1.6f);
                DemoArtBuilder.Sprite("Torch", wall, PrefabAuthoring.Sprite("Diamond"),
                    new Vector2(2.65f, sign * 2.5f), new Vector2(.35f, .7f), Gold, -13);
            }
            var gate = wall.gameObject.AddComponent<CityGate>();
            var area = wall.gameObject.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(5.4f, 6.5f);
            PrefabAuthoring.Set(gate, "clickArea", area);
            PrefabAuthoring.Set(gate, "highlight", glow);
        }

        private static void BuildTown(Transform parent)
        {
            var town = Marker(parent, "Town interior", new Vector3(-35.55556f, 0, 0));
            Box(town, "Town ground", 0, 0, 35.6f, 24, new Color(.25f, .27f, .24f), -30);
            Box(town, "East west street", 0, 0, 35.6f, 4.6f, new Color(.36f, .35f, .29f), -29);
            Box(town, "North south street", 0, 0, 5.5f, 24, new Color(.36f, .35f, .29f), -29);
            for (int x = -17; x <= 17; x++)
            {
                for (int y = -9; y <= 9; y++)
                {
                    if (Mathf.Abs(y) <= 2 || Mathf.Abs(x) <= 2)
                    {
                        Box(town, "Cobblestone", x, y, .86f, .78f, new Color(.39f, .39f, .33f), -28);
                    }
                }
            }
            House(town, "Barracks", new Vector2(-9, 4.5f), new Vector2(8, 5));
            House(town, "Smithy", new Vector2(9, 4.5f), new Vector2(7, 4.5f));
            House(town, "Storehouse", new Vector2(-10, -5), new Vector2(6, 4));
            House(town, "Chapel", new Vector2(10, -5), new Vector2(6, 4));
            DemoArtBuilder.Sprite("Plaza crest", town, PrefabAuthoring.Sprite("Ring"), Vector2.zero,
                Vector2.one * 6.3f, Gold * .65f, -26);
        }

        private static void House(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var root = Marker(parent, name, position);
            Box(root, "Shadow", .3f, -.3f, size.x + .4f, size.y + .4f, new Color(.13f, .15f, .13f), -26);
            Box(root, "Masonry", 0, 0, size.x, size.y, LightStone, -25);
            Box(root, "Slate roof", 0, .3f, size.x + .3f, size.y - .2f, Red, -24);
            Box(root, "Roof ridge", 0, .3f, .15f, size.y - .2f, Gold * .55f, -23);
            for (int i = -2; i <= 2; i++)
            {
                Box(root, "Roof tile seam", 0, i * .7f, size.x, .06f, new Color(.28f, .08f, .08f), -23);
            }
            Box(root, "Door", 0, -size.y / 2, 1.2f, .65f, new Color(.15f, .12f, .09f), -22);
        }

        private static void Banner(Transform parent, Vector2 position, float size)
        {
            Box(parent, "Crimson banner", position.x, position.y, size, size * 1.45f, Red, -15);
            Box(parent, "Banner cross", position.x, position.y, .16f, size, Gold, -14);
            Box(parent, "Banner crossbar", position.x, position.y + .15f, size * .6f, .16f, Gold, -14);
        }

        private static Transform Marker(Transform parent, string name, Vector3 position)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = position;
            return root;
        }

        private static SpriteRenderer Box(Transform parent, string name, float x, float y, float width, float height, Color color, int order)
        {
            return DemoArtBuilder.Sprite(name, parent, PrefabAuthoring.Sprite("Square"),
                new Vector2(x, y), new Vector2(width, height), color, order);
        }
    }
}
