using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class CitadelActorsBuilder
    {
        public static void Apply()
        {
            Knight();
            Enemy("EnemyNormal", new Color(.50f, .27f, .20f));
            Enemy("EnemyFast", new Color(.58f, .42f, .22f));
            Enemy("EnemyHeavy", new Color(.34f, .32f, .31f));
            var projectile = PrefabUtility.LoadPrefabContents("Assets/SwarmDemo/Prefabs/Projectile.prefab");
            try
            {
                projectile.transform.Find("Bolt").GetComponent<SpriteRenderer>().color = new Color(.94f, .82f, .47f);
                projectile.transform.Find("Trail").GetComponent<SpriteRenderer>().color = new Color(.84f, .64f, .30f, .28f);
                PrefabUtility.SaveAsPrefabAsset(projectile, "Assets/SwarmDemo/Prefabs/Projectile.prefab");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(projectile);
            }
        }

        private static void Knight()
        {
            const string path = "Assets/SwarmDemo/Prefabs/Player.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (!root.transform.Find("Knight helmet"))
                {
                    root.transform.Find("Pilot").GetComponent<SpriteRenderer>().color = new Color(.66f, .73f, .74f);
                    root.transform.Find("Core").gameObject.SetActive(false);
                    root.transform.Find("Shield ring").GetComponent<SpriteRenderer>().color = new Color(.80f, .64f, .32f, .55f);
                    Add(root.transform, "Crimson cloak", "Diamond", new Vector2(-.12f, -.26f), new Vector2(.8f, 1.0f), new Color(.45f, .10f, .12f), 2);
                    Add(root.transform, "Knight helmet", "Square", new Vector2(0, .13f), new Vector2(.47f, .47f), new Color(.83f, .85f, .78f), 5);
                    Add(root.transform, "Visor slit", "Square", new Vector2(.03f, .14f), new Vector2(.35f, .065f), new Color(.12f, .15f, .16f), 6);
                    Add(root.transform, "Helmet crest", "Square", new Vector2(-.03f, .24f), new Vector2(.09f, .33f), new Color(.65f, .19f, .17f), 7);
                    Add(root.transform, "Knight shield", "Diamond", new Vector2(-.38f, -.06f), new Vector2(.43f, .63f), new Color(.75f, .57f, .25f), 6);
                    var pivot = root.transform.Find("Weapon pivot");
                    pivot.Find("Barrel").GetComponent<SpriteRenderer>().color = new Color(.34f, .21f, .10f);
                    Add(pivot, "Crossbow limbs", "Square", new Vector2(.5f, 0), new Vector2(.12f, .68f), new Color(.68f, .65f, .51f), 5);
                    Add(pivot, "Crossbow string", "Square", new Vector2(.32f, 0), new Vector2(.025f, .6f), new Color(.91f, .85f, .63f), 5);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Enemy(string name, Color color)
        {
            string path = "Assets/SwarmDemo/Prefabs/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.transform.Find("Body").GetComponent<SpriteRenderer>().color = color;
                if (!root.transform.Find("Raider helmet"))
                {
                    float scale = name == "EnemyHeavy" ? 1.4f : name == "EnemyFast" ? .75f : 1;
                    Add(root.transform, "Raider helmet", "Square", new Vector2(0, .15f * scale), new Vector2(.44f, .37f) * scale, new Color(.40f, .39f, .34f), 4);
                    Add(root.transform, "Helmet slit", "Square", new Vector2(0, .16f * scale), new Vector2(.30f, .055f) * scale, new Color(.08f, .09f, .07f), 5);
                    Add(root.transform, "Raider blade", "Square", new Vector2(.40f, -.05f) * scale, new Vector2(.10f, .65f) * scale, new Color(.62f, .62f, .53f), 4);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Add(Transform parent, string name, string sprite, Vector2 position, Vector2 size, Color color, int order)
        {
            DemoArtBuilder.Sprite(name, parent, PrefabAuthoring.Sprite(sprite), position, size, color, order);
        }
    }
}
