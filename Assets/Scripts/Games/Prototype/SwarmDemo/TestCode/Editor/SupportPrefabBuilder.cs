using Peter28.System.SkillSystem;
using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class SupportPrefabBuilder
    {
        private static readonly Color Stone = new Color(.57f, .57f, .47f);
        private static readonly Color Blue = new Color(.24f, .58f, .67f);

        public static SupportBuilding Tower(string name, SupportAttackMode mode, Color accent)
        {
            var existing = PrefabAuthoring.Load(name);
            if (existing)
            {
                return existing.GetComponent<SupportBuilding>();
            }
            var root = new GameObject(name);
            root.AddComponent<SupportBuilding>();
            var weapon = root.AddComponent<TowerWeapon>();
            Sprite(root.transform, "Tower shadow", "Square", new Vector2(.1f, -.15f), new Vector2(1.65f, 1.65f), new Color(.13f, .14f, .11f), -10);
            Sprite(root.transform, "Tower plinth", "Square", Vector2.zero, Vector2.one * 1.5f, Stone, -9);
            Sprite(root.transform, "Tower inset", "Square", Vector2.zero, Vector2.one * 1.18f, new Color(.20f, .23f, .20f), -8);
            Sprite(root.transform, "Identity banner", "Square", new Vector2(-.60f, 0), new Vector2(.18f, 1), accent, -7);
            var turret = new GameObject("Turret").transform;
            turret.SetParent(root.transform, false);
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(turret, false);
            muzzle.localPosition = new Vector3(.9f, 0, 0);
            if (mode == SupportAttackMode.Arrow)
            {
                Sprite(turret, "Crossbow stock", "Square", new Vector2(.15f, 0), new Vector2(1.15f, .20f), new Color(.54f, .33f, .14f), 1);
                Sprite(turret, "Crossbow arms", "Square", new Vector2(.45f, 0), new Vector2(.16f, 1.15f), accent, 2);
                Sprite(turret, "Bow string", "Square", new Vector2(.12f, 0), new Vector2(.04f, 1), Color.white * .8f, 2);
            }
            else if (mode == SupportAttackMode.Explosion)
            {
                Sprite(turret, "Gun carriage", "Disc", Vector2.zero, Vector2.one * .95f, new Color(.32f, .24f, .16f), 1);
                Sprite(turret, "Cannon barrel", "Square", new Vector2(.4f, 0), new Vector2(1.15f, .52f), new Color(.20f, .22f, .22f), 2);
                Sprite(turret, "Barrel rim", "Square", new Vector2(.88f, 0), new Vector2(.14f, .62f), accent, 3);
            }
            else
            {
                Sprite(turret, "Rune ring", "Ring", Vector2.zero, Vector2.one * 1.05f, accent, 1);
                Sprite(turret, "Lightning crystal", "Diamond", Vector2.zero, new Vector2(.65f, 1.15f), accent, 2);
                muzzle.localPosition = Vector3.zero;
            }
            PrefabAuthoring.Set(weapon, "turret", turret);
            PrefabAuthoring.Set(weapon, "muzzle", muzzle);
            return PrefabAuthoring.Save(root, name).GetComponent<SupportBuilding>();
        }

        public static SupportBuilding Camp(string name, Color accent, string icon)
        {
            var existing = PrefabAuthoring.Load(name);
            if (existing)
            {
                return existing.GetComponent<SupportBuilding>();
            }
            var root = new GameObject(name);
            root.AddComponent<SupportBuilding>();
            var camp = root.AddComponent<CampSpawner>();
            Sprite(root.transform, "Camp ground", "Square", Vector2.zero, new Vector2(1.5f, 1.7f), new Color(.29f, .28f, .20f), -8);
            Sprite(root.transform, "Tent", "Diamond", Vector2.zero, new Vector2(1.6f, 1.9f), accent, -7);
            Sprite(root.transform, "Tent entrance", "Square", new Vector2(.45f, 0), new Vector2(.3f, .75f), new Color(.10f, .15f, .15f), -6);
            Sprite(root.transform, "Camp insignia", icon, new Vector2(-.2f, .12f), Vector2.one * .55f, new Color(.91f, .87f, .67f), -5);
            var spawn = new GameObject("Spawn point").transform;
            spawn.SetParent(root.transform, false);
            spawn.localPosition = new Vector3(1, 0, 0);
            PrefabAuthoring.Set(camp, "spawnPoint", spawn);
            return PrefabAuthoring.Save(root, name).GetComponent<SupportBuilding>();
        }

        public static AllyAgent Unit(string name, bool ranged, bool general)
        {
            var existing = PrefabAuthoring.Load(name);
            if (existing)
            {
                return existing.GetComponent<AllyAgent>();
            }
            var root = new GameObject(name);
            var unit = root.AddComponent<AllyAgent>();
            float scale = general ? 1.35f : .85f;
            Color accent = general ? new Color(.88f, .71f, .32f) : Blue;
            Sprite(root.transform, "Ally ring", "Ring", Vector2.zero, Vector2.one * scale, accent, 1);
            Sprite(root.transform, "Cloak", "Diamond", new Vector2(-.12f, -.17f), new Vector2(.6f, .85f) * scale, Blue, 2);
            var body = Sprite(root.transform, "Body", "Disc", Vector2.zero, Vector2.one * .65f * scale, new Color(.72f, .78f, .73f), 3);
            Sprite(root.transform, "Helmet", "Square", new Vector2(0, .12f), new Vector2(.4f, .35f) * scale, accent, 4);
            Sprite(root.transform, "Visor", "Square", new Vector2(.03f, .13f), new Vector2(.28f, .06f) * scale, new Color(.10f, .14f, .14f), 5);
            var weapon = new GameObject("Weapon").transform;
            weapon.SetParent(root.transform, false);
            if (ranged)
            {
                Sprite(weapon, "Bow", "Ring", new Vector2(.35f, 0), new Vector2(.30f, .62f), accent, 5);
            }
            else
            {
                Sprite(weapon, "Sword", "Square", new Vector2(.55f, 0), new Vector2(.8f, .1f) * scale, new Color(.84f, .85f, .76f), 5);
                Sprite(root.transform, "Shield", "Diamond", new Vector2(-.30f, 0), new Vector2(.34f, .50f) * scale, accent, 5);
            }
            PrefabAuthoring.Set(unit, "body", body);
            PrefabAuthoring.Set(unit, "weaponPivot", weapon);
            if (general)
            {
                var skill = AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/System/SkillSystem/TestCode/Skills/CitadelHammer.asset");
                PrefabAuthoring.Set(unit, "meleeSkill", skill);
            }
            return PrefabAuthoring.Save(root, name).GetComponent<AllyAgent>();
        }

        public static LightningArc Lightning()
        {
            var existing = PrefabAuthoring.Load("LightningArc");
            if (existing)
            {
                return existing.GetComponent<LightningArc>();
            }
            var root = new GameObject("LightningArc");
            var arc = root.AddComponent<LightningArc>();
            var line = root.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = .075f;
            line.startColor = new Color(.78f, .92f, 1);
            line.endColor = new Color(.45f, .65f, 1);
            line.sortingOrder = 15;
            line.numCapVertices = 2;
            const string path = "Assets/SwarmDemo/Art/Lightning.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(material, path);
            }
            line.sharedMaterial = material;
            PrefabAuthoring.Set(arc, "line", line);
            return PrefabAuthoring.Save(root, "LightningArc").GetComponent<LightningArc>();
        }

        private static SpriteRenderer Sprite(Transform parent, string name, string shape, Vector2 position, Vector2 size, Color color, int order)
        {
            return DemoArtBuilder.Sprite(name, parent, PrefabAuthoring.Sprite(shape), position, size, color, order);
        }
    }
}
