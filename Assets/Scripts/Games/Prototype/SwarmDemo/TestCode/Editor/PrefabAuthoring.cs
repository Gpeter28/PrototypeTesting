using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    // 仅在编辑器运行，生成可手工继续编辑的实际 Prefab 文件。
    public static class PrefabAuthoring
    {
        public const string Folder = "Assets/SwarmDemo/Prefabs/";

        public static void Set(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string property, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var array = serialized.FindProperty(property);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static GameObject Save(GameObject root, string name)
        {
            var asset = PrefabUtility.SaveAsPrefabAsset(root, Folder + name + ".prefab");
            Object.DestroyImmediate(root);
            return asset;
        }

        public static GameObject Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".prefab");
        }

        public static Sprite Sprite(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/SwarmDemo/Art/" + name + ".png");
        }

        public static GameObject Player()
        {
            var existing = Load("Player");
            if (existing)
            {
                return existing;
            }
            var root = new GameObject("Player");
            var player = root.AddComponent<PlayerController>();
            var weapon = root.AddComponent<WeaponController>();
            DemoArtBuilder.Sprite("Shadow", root.transform, Sprite("Disc"), new Vector2(.08f, -.12f), Vector2.one * .85f, new Color(0, 0, 0, .6f), 1);
            DemoArtBuilder.Sprite("Shield ring", root.transform, Sprite("Ring"), Vector2.zero, Vector2.one * 1.1f, new Color(.15f, .55f, .52f), 2);
            var body = DemoArtBuilder.Sprite("Pilot", root.transform, Sprite("Disc"), Vector2.zero, Vector2.one * .68f, DemoVisuals.Cyan, 4);
            DemoArtBuilder.Sprite("Core", root.transform, Sprite("Diamond"), Vector2.zero, Vector2.one * .30f, new Color(.02f, .18f, .22f), 5);
            var gun = new GameObject("Weapon pivot").transform;
            gun.SetParent(root.transform, false);
            DemoArtBuilder.Sprite("Barrel", gun, Sprite("Square"), new Vector2(.44f, 0), new Vector2(.65f, .19f), new Color(.8f, 1, .96f), 3);
            Set(player, "body", body);
            Set(player, "gun", gun);
            Set(player, "weapon", weapon);
            return Save(root, "Player");
        }

        public static GameObject Enemy(int kind)
        {
            string name = kind == 0 ? "EnemyNormal" : kind == 1 ? "EnemyFast" : "EnemyHeavy";
            var existing = Load(name);
            if (existing)
            {
                return existing;
            }
            var root = new GameObject(name);
            var enemy = root.AddComponent<EnemyAgent>();
            float radius = kind == 2 ? .63f : kind == 1 ? .30f : .43f;
            CircleCollider2D hurtbox = root.AddComponent<CircleCollider2D>();
            hurtbox.radius = radius;
            hurtbox.isTrigger = true;
            Color color = kind == 2 ? new Color(.78f, .38f, .96f) : kind == 1 ? new Color(1, .72f, .3f) : DemoVisuals.Orange;
            DemoArtBuilder.Sprite("Shadow", root.transform, Sprite("Disc"), new Vector2(.1f, -.13f), Vector2.one * radius * 2.2f, new Color(0, 0, 0, .45f), 1);
            var body = DemoArtBuilder.Sprite("Body", root.transform, Sprite(kind == 1 ? "Diamond" : "Disc"), Vector2.zero, Vector2.one * radius * 2, color, 3);
            DemoArtBuilder.Sprite("Eye", root.transform, Sprite("Square"), new Vector2(0, .06f), new Vector2(radius, .1f), new Color(.16f, .06f, .1f), 4);
            Set(enemy, "body", body);
            return Save(root, name);
        }

        public static GameObject Projectile()
        {
            var existing = Load("Projectile");
            if (existing)
            {
                return existing;
            }
            var root = new GameObject("Projectile");
            var projectile = root.AddComponent<Peter28.Games.Prototype.SwarmDemo.Projectile>();
            var view = root.AddComponent<ProjectileView>();
            var body = DemoArtBuilder.Sprite("Bolt", root.transform, Sprite("Square"), Vector2.zero, new Vector2(.38f, .12f), DemoVisuals.Cyan, 8);
            var tail = DemoArtBuilder.Sprite("Trail", root.transform, Sprite("Square"), new Vector2(-.3f, 0), new Vector2(.6f, .055f), new Color(.25f, .95f, .86f, .25f), 7);
            Set(view, "body", body);
            Set(view, "tail", tail);
            Set(projectile, "view", view);
            return Save(root, "Projectile");
        }

        public static GameObject Experience()
        {
            var existing = Load("ExperienceOrb");
            if (existing)
            {
                return existing;
            }
            var root = new GameObject("ExperienceOrb");
            root.AddComponent<ExperienceOrb>();
            DemoArtBuilder.Sprite("XP", root.transform, Sprite("Diamond"), Vector2.zero, Vector2.one * .22f, DemoVisuals.Cyan, 2);
            return Save(root, "ExperienceOrb");
        }

        public static GameObject Impact()
        {
            var existing = Load("ImpactPulse");
            if (existing)
            {
                return existing;
            }
            var root = new GameObject("ImpactPulse");
            var pulse = root.AddComponent<ImpactPulse>();
            var visual = DemoArtBuilder.Sprite("Ring", root.transform, Sprite("Ring"), Vector2.zero, Vector2.one, DemoVisuals.Cyan, 9);
            Set(pulse, "visual", visual);
            return Save(root, "ImpactPulse");
        }
    }
}
