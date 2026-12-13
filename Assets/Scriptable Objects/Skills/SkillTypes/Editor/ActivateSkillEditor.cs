using UnityEditor;

[CustomEditor(typeof(Activate))]
public class ActivateSkillEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("m_manaCost"));

        EditorGUILayout.Space();

        DrawPropertiesExcluding(
            serializedObject,
            "m_Script",
            "m_manaCost");

        serializedObject.ApplyModifiedProperties();
    }
}
