using UnityEditor;
using UnityEngine;

namespace SwarmDemo.Editor
{
    public static class DemoProjectileAssets
    {
        [MenuItem("Tools/Swarm Demo/Ensure Projectile Assets")]
        public static void Ensure()
        {
            const string folder = "Assets/SwarmDemo/Data/";
            var straight = LoadOrCreate<StraightTrajectoryTemplate>(folder + "StraightTrajectory.asset");
            LoadOrCreate<SineTrajectoryTemplate>(folder + "SineTrajectory.asset");
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(folder + "StarterWeapon.asset");
            if (!weapon)
            {
                throw new System.InvalidOperationException("StarterWeapon asset is missing.");
            }

            if (!weapon.projectile)
            {
                var projectile = LoadOrCreate<ProjectileDefinition>(folder + "StarterProjectile.asset");
                projectile.trajectory = straight;
                projectile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/SwarmDemo/Art/Square.png");
                // 原始 Demo 参数已核对：18 单位/秒、2 秒，飞行距离上限相同。
                projectile.speed = 18;
                projectile.lifetime = 2;
                projectile.maxDistance = 36;
                weapon.projectile = projectile;
                EditorUtility.SetDirty(projectile);
                EditorUtility.SetDirty(weapon);
            }

            AssetDatabase.SaveAssets();
        }

        static T LoadOrCreate<T>(string path)
            where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
