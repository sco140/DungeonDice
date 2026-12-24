using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GameUtility;
using UnityEditor;
using UnityEngine;

internal static class SkillDataDictionaryEditor
{
    private const float ButtonWidth = 25f;
    private static readonly Dictionary<string, string> KeyLabels = typeof(SkillDataNameList)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(field => field.IsLiteral && !field.IsInitOnly && field.FieldType == typeof(string))
        .OrderBy(field => field.Name, StringComparer.Ordinal)
        .GroupBy(field => (string)field.GetRawConstantValue(), StringComparer.Ordinal)
        .ToDictionary(group => group.Key, group => ObjectNames.NicifyVariableName(group.First().Name), StringComparer.Ordinal);
    private static readonly string[] AvailableKeys = KeyLabels.Keys
        .OrderBy(key => key, StringComparer.Ordinal)
        .ToArray();

    public static float GetHeight(SerializedProperty property)
    {
        float line = EditorGUIUtility.singleLineHeight;
        if (!property.isExpanded)
        {
            return line;
        }

        var keys = property.FindPropertyRelative("keys");
        var values = property.FindPropertyRelative("values");
        if (property.serializedObject.isEditingMultipleObjects || keys.arraySize != values.arraySize)
        {
            return line * 3f + 6f;
        }
        return line + (keys.arraySize + 1) * (line + 2f);
    }

    public static void Draw(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        float line = EditorGUIUtility.singleLineHeight;
        property.isExpanded = EditorGUI.Foldout(new Rect(position.x, position.y, position.width, line),
            property.isExpanded, label, true);
        if (!property.isExpanded)
        {
            EditorGUI.EndProperty();
            return;
        }

        var keys = property.FindPropertyRelative("keys");
        var values = property.FindPropertyRelative("values");
        float y = position.y + line + 2f;
        if (property.serializedObject.isEditingMultipleObjects || keys.arraySize != values.arraySize)
        {
            string message = property.serializedObject.isEditingMultipleObjects
                ? "Edit skill data on one object at a time."
                : "Skill data has mismatched keys and values; no entries were changed.";
            EditorGUI.HelpBox(new Rect(position.x, y, position.width, line * 2f + 2f), message, MessageType.Warning);
            EditorGUI.EndProperty();
            return;
        }

        EditorGUI.indentLevel++;
        for (int i = 0; i < keys.arraySize; i++)
        {
            Rect keyRect = new Rect(position.x, y, position.width * 0.45f, line);
            Rect valueRect = new Rect(position.x + position.width * 0.5f, y, position.width * 0.40f, line);
            Rect removeRect = new Rect(position.x + position.width - ButtonWidth, y, ButtonWidth, line);
            string current = keys.GetArrayElementAtIndex(i).stringValue;
            string[] choices = GetChoices(keys, i);
            bool currentAvailable = choices.Contains(current);
            var labels = new List<string>();
            if (!currentAvailable)
            {
                labels.Add(GetUnavailableLabel(current));
            }
            labels.AddRange(GetChoiceLabels(choices));
            int selected = currentAvailable ? Array.IndexOf(choices, current) : 0;
            EditorGUI.BeginChangeCheck();
            int next = EditorGUI.Popup(keyRect, selected, labels.ToArray());
            if (EditorGUI.EndChangeCheck())
            {
                int choiceIndex = next - (currentAvailable ? 0 : 1);
                if (choiceIndex >= 0 && choiceIndex < choices.Length)
                {
                    TrySelect(keys, i, choices[choiceIndex]);
                }
            }
            EditorGUI.PropertyField(valueRect, values.GetArrayElementAtIndex(i), GUIContent.none);
            if (GUI.Button(removeRect, "-"))
            {
                Remove(keys, values, i);
                break;
            }
            y += line + 2f;
        }

        using (new EditorGUI.DisabledScope(GetChoices(keys, -1).Length == 0))
        {
            if (GUI.Button(new Rect(position.x, y, position.width, line), "Add Entry"))
            {
                TryAdd(keys, values);
            }
        }
        EditorGUI.indentLevel--;
        EditorGUI.EndProperty();
    }

    public static string[] GetChoices(SerializedProperty keys, int index)
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < keys.arraySize; i++)
        {
            if (i != index)
            {
                used.Add(keys.GetArrayElementAtIndex(i).stringValue);
            }
        }
        return AvailableKeys.Where(key => !used.Contains(key)).ToArray();
    }

    public static string[] GetChoiceLabels(string[] choices)
    {
        return choices.Select(key => KeyLabels[key]).ToArray();
    }

    public static string GetUnavailableLabel(string key)
    {
        string reason = AvailableKeys.Contains(key) ? "Duplicate" : "Unknown";
        return $"{reason}: {(string.IsNullOrEmpty(key) ? "(empty)" : key)}";
    }

    public static void Remove(SerializedProperty keys, SerializedProperty values, int index)
    {
        keys.DeleteArrayElementAtIndex(index);
        values.DeleteArrayElementAtIndex(index);
    }

    public static bool TrySelect(SerializedProperty keys, int index, string key)
    {
        if (index < 0 || index >= keys.arraySize || !GetChoices(keys, index).Contains(key))
        {
            return false;
        }
        keys.GetArrayElementAtIndex(index).stringValue = key;
        return true;
    }

    public static bool TryAdd(SerializedProperty keys, SerializedProperty values)
    {
        if (keys.arraySize != values.arraySize)
        {
            return false;
        }
        string next = GetChoices(keys, -1).FirstOrDefault();
        if (next == null)
        {
            return false;
        }
        int index = keys.arraySize;
        keys.InsertArrayElementAtIndex(index);
        values.InsertArrayElementAtIndex(index);
        keys.GetArrayElementAtIndex(index).stringValue = next;
        values.GetArrayElementAtIndex(index).intValue = 0;
        return true;
    }
}
