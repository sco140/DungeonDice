using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GameUtility
{
    public enum DiceType
    {
        Burn,
        Resource,
        MAX
    }

    public enum DamageType
    {
        Normal,
        Burn,
        Bleeding
    }
    public enum ResourceDiceFaceValue
    {
        RED,
        BLUE,
        YELLOW,
        BLANK,
        MAX
    }

    public enum ManaColor
    {
        Generic,
        Red,
        Yellow,
        Blue,
    }

    [Serializable]
    public struct Mana
    {
        public uint m_generic;
        public uint m_red;
        public uint m_yellow;
        public uint m_blue;
    }
    [CustomPropertyDrawer(typeof(Mana))]
    public class ManaPropertyDrawer : PropertyDrawer
    {
        const float labelWidth = 15f;
        const float fieldWidth = 35f;
        const float spacing = 5f;

        public override float GetPropertyHeight(
            SerializedProperty property,
            GUIContent label)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        public override void OnGUI(
            Rect position,
            SerializedProperty property,
            GUIContent label)
        {
            //var generic = property.FindPropertyRelative("m_generic");
            var red = property.FindPropertyRelative("m_red");
            var yellow = property.FindPropertyRelative("m_yellow");
            var blue = property.FindPropertyRelative("m_blue");

            position = EditorGUI.PrefixLabel(position, label);

            //DrawManaField(ref position, generic, "G",
            //    labelWidth, fieldWidth, spacing);

            DrawManaField(ref position, red, "R",
                labelWidth, fieldWidth, spacing);

            DrawManaField(ref position, yellow, "Y",
                labelWidth, fieldWidth, spacing);

            DrawManaField(ref position, blue, "B",
                labelWidth, fieldWidth, spacing);
        }

        private void DrawManaField(
            ref Rect position,
            SerializedProperty property,
            string label,
            float labelWidth,
            float fieldWidth,
            float spacing)
        {
            EditorGUI.LabelField(
                new Rect(
                    position.x,
                    position.y,
                    labelWidth,
                    position.height),
                label);

            position.x += labelWidth;

            EditorGUI.PropertyField(
                new Rect(
                    position.x,
                    position.y,
                    fieldWidth,
                    position.height),
                property,
                GUIContent.none);

            position.x += fieldWidth + spacing;
        }
    }

    [Serializable]
    public struct EffectInfo
    {
        UnitController owner;
        UnitController target;
        Dictionary<string, int> effectParams;
    }
    [Serializable]
    public struct StatusPackage
    {
        public UnitController target;
        public StatusTypes statusEffect;
        public Dictionary<string, int> statusParams;
    }
    public enum TriggerType
    {
        BeforeTurnStart,
        AfterTurnStart,
        BeforeTurnEnd,
        AfterTurnEnd,
        BeforeSkillActivate,
        AfterSkillActivate,
        BeforeResourceGain,
        AfterResourceGain,
        BeforeRollDice,
        AfterRollDice,
        BeforeDamageTaken,
        AfterDamageTaken,
        MAX
    }

    [Serializable]
    public class SerializableDictionary<TKey, TValue> : Dictionary<TKey, TValue>, ISerializationCallbackReceiver
    {
        [SerializeField] private List<TKey> keys = new List<TKey>();
        [SerializeField] private List<TValue> values = new List<TValue>();

        public void OnBeforeSerialize()
        {
            keys.Clear();
            values.Clear();
            foreach (var kvp in this)
            {
                keys.Add(kvp.Key);
                values.Add(kvp.Value);
            }
        }

        public void OnAfterDeserialize()
        {
            Clear();

            if (keys.Count != values.Count)
            {
                Debug.LogError(
                    $"SerializableDictionary mismatch. Keys:{keys.Count} Values:{values.Count}");
            }

            int count = Mathf.Min(keys.Count, values.Count);

            for (int i = 0; i < count; i++)
            {
                var key = keys[i];

                if (key == null)
                    continue;

                if (ContainsKey(key))
                {
                    Debug.LogWarning($"Duplicate key: {key}");
                    continue;
                }

                Add(key, values[i]);
            }
        }
    }

    [CustomPropertyDrawer(typeof(SerializableDictionary<,>), true)]
    public class SerializableDictionaryDrawer : PropertyDrawer
    {
        private const float ButtonWidth = 25f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (!property.isExpanded)
                return EditorGUIUtility.singleLineHeight;

            SerializedProperty keys = property.FindPropertyRelative("keys");

            return EditorGUIUtility.singleLineHeight +
                   (keys.arraySize + 1) * (EditorGUIUtility.singleLineHeight + 2);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty keys = property.FindPropertyRelative("keys");
            SerializedProperty values = property.FindPropertyRelative("values");

            property.isExpanded = EditorGUI.Foldout(
                new Rect(
                    position.x,
                    position.y,
                    position.width,
                    EditorGUIUtility.singleLineHeight),
                property.isExpanded,
                label,
                true);

            if (!property.isExpanded)
                return;

            EditorGUI.indentLevel++;

            float y = position.y + EditorGUIUtility.singleLineHeight + 2;
            float lineHeight = EditorGUIUtility.singleLineHeight;

            int maxSize = Mathf.Max(keys.arraySize, values.arraySize);

            while (keys.arraySize < maxSize)
                keys.InsertArrayElementAtIndex(keys.arraySize);

            while (values.arraySize < maxSize)
                values.InsertArrayElementAtIndex(values.arraySize);

            for (int i = 0; i < maxSize; i++)
            {
                Rect keyRect = new Rect(
                    position.x,
                    y,
                    position.width * 0.45f,
                    lineHeight);

                Rect valueRect = new Rect(
                    position.x + position.width * 0.5f,
                    y,
                    position.width * 0.40f,
                    lineHeight);

                Rect removeRect = new Rect(
                    position.x + position.width - ButtonWidth,
                    y,
                    ButtonWidth,
                    lineHeight);

                EditorGUI.PropertyField(
                    keyRect,
                    keys.GetArrayElementAtIndex(i),
                    GUIContent.none);

                EditorGUI.PropertyField(
                    valueRect,
                    values.GetArrayElementAtIndex(i),
                    GUIContent.none);

                if (GUI.Button(removeRect, "-"))
                {
                    keys.DeleteArrayElementAtIndex(i);
                    values.DeleteArrayElementAtIndex(i);
                    break;
                }

                y += lineHeight + 2;
            }

            Rect addRect = new Rect(
                position.x,
                y,
                position.width,
                lineHeight);

            if (GUI.Button(addRect, "Add Entry"))
            {
                keys.arraySize++;
                values.arraySize++;
                SetDefaults(ref keys);
                SetDefaults(ref values);
            }

            EditorGUI.indentLevel--;
        }
        
        private void SetDefaults(ref SerializedProperty property)
        {
            var keyProp = property.GetArrayElementAtIndex(property.arraySize - 1);

            switch (keyProp.propertyType)
            {
                case SerializedPropertyType.String:
                    keyProp.stringValue = "";
                    break;

                case SerializedPropertyType.Integer:
                    keyProp.intValue = 0;
                    break;

                case SerializedPropertyType.Float:
                    keyProp.floatValue = 0f;
                    break;

                case SerializedPropertyType.Boolean:
                    keyProp.boolValue = false;
                    break;

                case SerializedPropertyType.ObjectReference:
                    keyProp.objectReferenceValue = null;
                    break;
                default:
                    Debug.LogWarning($"Unsupported property type: {keyProp.propertyType}");
                    break;
            }
        }
    }
}
