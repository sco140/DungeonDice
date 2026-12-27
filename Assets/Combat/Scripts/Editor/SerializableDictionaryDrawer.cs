using GameUtility;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(SerializableDictionary<,>), true)]
public class SerializableDictionaryDrawer : PropertyDrawer
{
    private const float ButtonWidth = 25f;

    private bool IsSkillData => fieldInfo != null && fieldInfo.DeclaringType == typeof(BaseSkill) &&
        fieldInfo.Name == nameof(BaseSkill.m_skillData);

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (IsSkillData)
        {
            return SkillDataDictionaryEditor.GetHeight(property);
        }

        if (!property.isExpanded)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        SerializedProperty keys = property.FindPropertyRelative("keys");
        return EditorGUIUtility.singleLineHeight +
            (keys.arraySize + 1) * (EditorGUIUtility.singleLineHeight + 2);
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (IsSkillData)
        {
            SkillDataDictionaryEditor.Draw(position, property, label);
            return;
        }

        SerializedProperty keys = property.FindPropertyRelative("keys");
        SerializedProperty values = property.FindPropertyRelative("values");

        property.isExpanded = EditorGUI.Foldout(
            new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight),
            property.isExpanded,
            label,
            true);

        if (!property.isExpanded)
        {
            return;
        }

        EditorGUI.indentLevel++;
        float y = position.y + EditorGUIUtility.singleLineHeight + 2;
        float lineHeight = EditorGUIUtility.singleLineHeight;
        int maxSize = Mathf.Max(keys.arraySize, values.arraySize);

        while (keys.arraySize < maxSize)
        {
            keys.InsertArrayElementAtIndex(keys.arraySize);
        }

        while (values.arraySize < maxSize)
        {
            values.InsertArrayElementAtIndex(values.arraySize);
        }

        for (int i = 0; i < maxSize; i++)
        {
            Rect keyRect = new Rect(position.x, y, position.width * 0.45f, lineHeight);
            Rect valueRect = new Rect(position.x + position.width * 0.5f, y, position.width * 0.40f, lineHeight);
            Rect removeRect = new Rect(position.x + position.width - ButtonWidth, y, ButtonWidth, lineHeight);

            EditorGUI.PropertyField(keyRect, keys.GetArrayElementAtIndex(i), GUIContent.none);
            EditorGUI.PropertyField(valueRect, values.GetArrayElementAtIndex(i), GUIContent.none);

            if (GUI.Button(removeRect, "-"))
            {
                keys.DeleteArrayElementAtIndex(i);
                values.DeleteArrayElementAtIndex(i);
                break;
            }

            y += lineHeight + 2;
        }

        Rect addRect = new Rect(position.x, y, position.width, lineHeight);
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
