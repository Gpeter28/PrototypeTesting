using UnityEditor;
using UnityEngine;

namespace Peter28.Games.Prototype.SwarmDemo.Editor
{
    public static class CitadelActorsBuilder
    {
        private const string ArtFolder = "Assets/SwarmDemo/Art/Heraldry/";
        private static readonly Color BodyTint = new Color(.83f, .85f, .88f);

        [MenuItem("Tools/Swarm Demo/Apply Heraldic Miniatures")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new global::System.InvalidOperationException("Apply heraldic miniatures in Edit mode.");
            }

            Edit("Player", root =>
            {
                Hide(root, "Shadow", "Shield ring", "Core", "Crimson cloak", "Knight helmet", "Visor slit",
                    "Helmet crest", "Knight shield", "Weapon pivot/Crossbow limbs", "Weapon pivot/Crossbow string");
                Paint(root, "Pilot", "StoneoathKnight", Vector2.zero, 1.59f, 4, BodyTint);
                Paint(root, "Weapon pivot/Barrel", "CastleCrossbow", new Vector2(.46f, 0), .45f, 5, Color.white);
            });

            Raider("EnemyNormal", "HornedAxeman", 1.29f);
            Raider("EnemyFast", "DuneRunner", 1.14f);
            Raider("EnemyHeavy", "BardedReaver", 1.75f);
            Ally("AllyInfantry", "HouseholdGuard", 1.18f, "Sword", "SideSword", .16f);
            Ally("AllyArcher", "HouseholdBowman", 1.16f, "Bow", "Longbow", .46f);
            Ally("AllyGeneral", "HouseholdMarshal", 1.47f, "Sword", "SideSword", .21f);

            Camp("InfantryCamp", "PikeLodge");
            Camp("ArcherCamp", "BowyersLodge");
            Camp("GeneralCamp", "MarshalsPavilion");

            Tower("ArrowTower", "PalisadeTower", "Crossbow stock", "TorsionBallista", .92f);
            Tower("CannonTower", "BombardKeep", "Cannon barrel", "BronzeBombard", .82f);
            Tower("LightningTower", "StormBelfry", "Lightning crystal", "StormReliquary", 1.05f);
            Edit("Projectile", root =>
            {
                Paint(root, "Bolt", "FletchedBolt", Vector2.zero, .12f, 8, Color.white);
                root.Find("Trail").GetComponent<SpriteRenderer>().color = new Color(.91f, .74f, .44f, .32f);
            });
        }

        private static void Raider(string prefab, string painting, float height)
        {
            Edit(prefab, root =>
            {
                Hide(root, "Shadow", "Eye", "Raider helmet", "Helmet slit", "Raider blade");
                Paint(root, "Body", painting, Vector2.zero, height, 3, BodyTint);
            });
        }

        private static void Ally(string prefab, string painting, float height, string grip, string blade, float bladeHeight)
        {
            Edit(prefab, root =>
            {
                Hide(root, "Ally ring", "Cloak", "Helmet", "Visor", "Shield");
                Paint(root, "Body", painting, Vector2.zero, height, 3, BodyTint);
                Paint(root, "Weapon/" + grip, blade, new Vector2(.44f, 0), bladeHeight, 5, Color.white);
            });
        }

        private static void Camp(string prefab, string painting)
        {
            Edit(prefab, root =>
            {
                Hide(root, "Camp ground", "Tent entrance", "Camp insignia");
                Paint(root, "Tent", painting, Vector2.zero, 2.05f, -7, Color.white);
            });
        }

        private static void Tower(string prefab, string basePainting, string mount, string weaponPainting, float weaponHeight)
        {
            Edit(prefab, root =>
            {
                Hide(root, "Tower shadow", "Tower inset", "Identity banner", "Turret/Crossbow arms",
                    "Turret/Bow string", "Turret/Gun carriage", "Turret/Barrel rim", "Turret/Rune ring");
                Paint(root, "Tower plinth", basePainting, new Vector2(0, -.46f), 2.04f, -9, Color.white);
                float offset = mount == "Lightning crystal" ? 0 : .18f;
                Paint(root, "Turret/" + mount, weaponPainting, new Vector2(offset, 0), weaponHeight, 2, Color.white);
            });
        }

        private static void Paint(Transform root, string node, string painting, Vector2 position, float height, int order, Color tint)
        {
            string path = ArtFolder + painting + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer)
            {
                throw new global::System.InvalidOperationException("Missing heraldic miniature at " + path);
            }
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
                || importer.filterMode != FilterMode.Point || importer.mipmapEnabled
                || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.spritePixelsPerUnit != 64)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 64;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var renderer = root.Find(node).GetComponent<SpriteRenderer>();
            renderer.enabled = true;
            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.sortingOrder = order;
            renderer.transform.localPosition = position;
            renderer.transform.localRotation = Quaternion.identity;
            renderer.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
        }

        private static void Hide(Transform root, params string[] oldDetails)
        {
            foreach (string path in oldDetails)
            {
                var old = root.Find(path);
                if (old)
                {
                    old.GetComponent<SpriteRenderer>().enabled = false;
                }
            }
        }

        private static void Edit(string name, global::System.Action<Transform> paint)
        {
            string path = PrefabAuthoring.Folder + name + ".prefab";
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                paint(scope.prefabContentsRoot.transform);
            }
        }
    }
}
