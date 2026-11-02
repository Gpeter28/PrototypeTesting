using global::System;
using global::System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

namespace Peter28.System.BuffSystem
{
    public static class CreateBuffDemo
    {
        public const string Root = "Assets/Scripts/System/BuffSystem/TestCode/Demo";

        [MenuItem("Tools/Peter28/Buff System/Create Demo Assets And Scene")]
        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Create the demo outside Play mode.");
            }

            if (AssetDatabase.IsValidFolder(Root))
            {
                Debug.Log("Buff demo already exists: " + Root);
                return;
            }

            AssetDatabase.CreateFolder("Assets/Scripts/System/BuffSystem/TestCode", "Demo");
            var dot = BuffTestAssets.Make<DotDamageEffectDefinition>("{\"interval\":1,\"damage\":10,\"scaleWithStacks\":true}");
            var attribute = BuffTestAssets.Make<AttributeModifierEffectDefinition>("{\"attribute\":\"Attack\",\"percent\":0.2,\"scaleWithStacks\":true}");
            var area = BuffTestAssets.Make<PeriodicAreaDamageEffectDefinition>("{\"interval\":1,\"damage\":10,\"radius\":3,\"scaleWithStacks\":true}");
            AssetDatabase.CreateAsset(dot, Root + "/PoisonDamage.asset");
            AssetDatabase.CreateAsset(attribute, Root + "/AttackModifier.asset");
            AssetDatabase.CreateAsset(area, Root + "/FlameAreaDamage.asset");
            BuffDefinition poison = BuffTestAssets.Definition("Poison", new BuffEffectDefinition[]
            {
                dot
            });
            BuffDefinition empower = BuffTestAssets.Definition("Empower", new BuffEffectDefinition[]
            {
                attribute
            });
            BuffDefinition flame = BuffTestAssets.Definition("Flame", new BuffEffectDefinition[]
            {
                attribute, area
            });
            AssetDatabase.CreateAsset(poison, Root + "/Poison.asset");
            AssetDatabase.CreateAsset(empower, Root + "/Empower.asset");
            AssetDatabase.CreateAsset(flame, Root + "/Flame.asset");
            var settings = BuffTestAssets.Make<BuffDemoSettings>("{\"MaximumHealth\":1000,\"BaseAttack\":100}");
            settings.Poison = poison;
            settings.Empower = empower;
            settings.Flame = flame;
            AssetDatabase.CreateAsset(settings, Root + "/DemoSettings.asset");

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                GameObject target = Actor("Buff Target", Vector3.zero, settings, 0);
                GameObject enemy = Actor("Nearby Enemy", new Vector3(2f, 0f, 0f), settings, 1);
                GameObject cameraObject = new GameObject("Demo Camera");
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.transform.position = new Vector3(1f, 6f, -9f);
                camera.transform.LookAt(new Vector3(1f, 0f, 0f));
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.08f, 0.10f, 0.14f);
                GameObject lightObject = new GameObject("Demo Light");
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
                GameObject hud = new GameObject("Buff Demo Controls");
                BuffSystemDemo demo = hud.AddComponent<BuffSystemDemo>();
                SetReference(demo, "settings", settings);
                SetReference(demo, "target", target.GetComponent<BuffComponent>());
                SetReference(demo, "nearbyEnemy", enemy.GetComponent<BuffDemoActor>());
                EditorSceneManager.SaveScene(scene, "Assets/Scenes/BuffSystemDemo.unity");
            }
            finally
            {
                if (previous.IsValid())
                {
                    SceneManager.SetActiveScene(previous);
                }

                EditorSceneManager.CloseScene(scene, true);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Created Buff demo: " + "Assets/Scenes/BuffSystemDemo.unity");
        }

        private static GameObject Actor(string name, Vector3 position, BuffDemoSettings settings, int team)
        {
            GameObject actor = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            actor.name = name;
            actor.transform.position = position;
            BuffDemoActor receiver = actor.AddComponent<BuffDemoActor>();
            actor.AddComponent<BuffComponent>();
            SetReference(receiver, "settings", settings);
            SerializedObject data = new SerializedObject(receiver);
            data.FindProperty("team").intValue = team;
            data.ApplyModifiedPropertiesWithoutUndo();
            return actor;
        }

        private static void SetReference(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            SerializedObject data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

