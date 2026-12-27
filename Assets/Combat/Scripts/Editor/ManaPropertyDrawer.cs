using GameUtility;
using UnityEditor;
using UnityEngine;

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
        var red = property.FindPropertyRelative("m_red");
        var yellow = property.FindPropertyRelative("m_yellow");
        var blue = property.FindPropertyRelative("m_blue");

        position = EditorGUI.PrefixLabel(position, label);
        DrawManaField(ref position, red, "R");
        DrawManaField(ref position, yellow, "Y");
        DrawManaField(ref position, blue, "B");
    }

    private void DrawManaField(
        ref Rect position,
        SerializedProperty property,
        string label)
    {
        EditorGUI.LabelField(
            new Rect(position.x, position.y, labelWidth, position.height),
            label);

        position.x += labelWidth;
        EditorGUI.PropertyField(
            new Rect(position.x, position.y, fieldWidth, position.height),
            property,
            GUIContent.none);
        position.x += fieldWidth + spacing;
    }
}
