using global::System;
using global::System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

namespace Peter28.System.BuffSystem
{
    public static class BuffTestAssets
    {
        public static T Make<T>(string json) where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            JsonUtility.FromJsonOverwrite(json, asset);
            return asset;
        }

        public static BuffDefinition Definition(string id, BuffEffectDefinition[] effects, BuffStackMode mode = BuffStackMode.Stack,
            BuffOverflowMode overflow = BuffOverflowMode.Refresh, int maxStacks = 3, bool refresh = true, float duration = 5f)
        {
            BuffDefinition definition = ScriptableObject.CreateInstance<BuffDefinition>();
            SerializedObject data = new SerializedObject(definition);
            data.FindProperty("buffId").stringValue = id;
            data.FindProperty("duration").floatValue = duration;
            data.FindProperty("stackMode").enumValueIndex = (int)mode;
            data.FindProperty("overflowMode").enumValueIndex = (int)overflow;
            data.FindProperty("maxStacks").intValue = maxStacks;
            data.FindProperty("refreshDuration").boolValue = refresh;
            SerializedProperty array = data.FindProperty("effects");
            array.arraySize = effects.Length;
            for (int index = 0; index < effects.Length; index++)
            {
                array.GetArrayElementAtIndex(index).objectReferenceValue = effects[index];
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }
    }
}

