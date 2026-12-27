using System;
using System.Linq;
using System.Reflection;
using GameUtility;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class SkillDataDictionaryEditorTests
{
    private Activate m_skill;
    private SerializedObject m_serialized;
    private string m_assetPath;
    private Type m_editor;

    [SetUp]
    public void SetUp()
    {
        m_editor = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("SkillDataDictionaryEditor"))
            .FirstOrDefault(type => type != null);
        Assert.That(m_editor, Is.Not.Null);
        m_skill = ScriptableObject.CreateInstance<Activate>();
        m_skill.m_skillData = new SerializableDictionary<string, int>();
        m_assetPath = "Assets/SkillDataDictionaryTest_" + Guid.NewGuid().ToString("N") + ".asset";
        AssetDatabase.CreateAsset(m_skill, m_assetPath);
        m_serialized = new SerializedObject(m_skill);
    }

    [TearDown]
    public void TearDown()
    {
        m_serialized?.Dispose();
        if (!string.IsNullOrEmpty(m_assetPath))
        {
            AssetDatabase.DeleteAsset(m_assetPath);
        }
        else if (m_skill != null)
        {
            Object.DestroyImmediate(m_skill);
        }
    }

    [Test]
    public void OptionsComeFromSkillDataNameList()
    {
        var expected = typeof(SkillDataNameList).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()).Distinct().OrderBy(key => key, StringComparer.Ordinal);
        Assert.That(Choices(-1), Is.EqualTo(expected));
    }

    [Test]
    public void DropdownShowsNicifiedConstantNamesButStoresOriginalKeyValues()
    {
        var choices = Choices(-1);
        var labels = (string[])Call("GetChoiceLabels", (object)choices);
        foreach (var field in typeof(SkillDataNameList).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string)))
        {
            int index = Array.IndexOf(choices, (string)field.GetRawConstantValue());
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            Assert.That(labels[index], Is.EqualTo(ObjectNames.NicifyVariableName(field.Name)));
        }
        Assert.That(labels[Array.IndexOf(choices, SkillDataNameList.Armor)], Is.EqualTo("Armor"));
        int durationIndex = Array.IndexOf(choices, SkillDataNameList.Cooldown);
        Assert.That(labels[durationIndex], Is.EqualTo("Cooldown"));
        Assert.That(choices, Does.Not.Contain("usagecooldownduration"));
        Assert.That(labels[Array.IndexOf(choices, SkillDataNameList.UsageCooldown)], Is.EqualTo("Usage Cooldown"));

        Assert.That(Add(), Is.True);
        Assert.That(Select(0, choices[durationIndex]), Is.True);
        Values.GetArrayElementAtIndex(0).intValue = 7;
        Assert.That(Keys.GetArrayElementAtIndex(0).stringValue, Is.EqualTo("cooldown"));
        m_serialized.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(m_assetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var loaded = AssetDatabase.LoadAssetAtPath<Activate>(m_assetPath);
        Assert.That(loaded.m_skillData["cooldown"], Is.EqualTo(7));
        Assert.That(loaded.m_skillData.ContainsKey("Cooldown"), Is.False);
    }

    [Test]
    public void AddAndSelectionPreventDuplicatesAndPreserveValues()
    {
        Assert.That(Add(), Is.True);
        Assert.That(Add(), Is.True);
        Assert.That(Select(0, SkillDataNameList.Damage), Is.True);
        Values.GetArrayElementAtIndex(0).intValue = 7;
        Assert.That(Select(1, SkillDataNameList.Damage), Is.False);
        var filtered = Choices(1);
        Assert.That(filtered, Does.Not.Contain(SkillDataNameList.Damage));
        var labels = (string[])Call("GetChoiceLabels", (object)filtered);
        Assert.That(labels[Array.IndexOf(filtered, SkillDataNameList.UsageCooldown)], Is.EqualTo("Usage Cooldown"));
        Assert.That(Values.GetArrayElementAtIndex(0).intValue, Is.EqualTo(7));
        Assert.That(Select(0, SkillDataNameList.Burn), Is.True);
        Assert.That(Values.GetArrayElementAtIndex(0).intValue, Is.EqualTo(7));
    }

    [TestCase("legacy-key")]
    [TestCase("usagecooldownduration")]
    public void UnknownKeyRemainsUntilExplicitlyReplaced(string key)
    {
        Assert.That(Add(), Is.True);
        Keys.GetArrayElementAtIndex(0).stringValue = key;
        Values.GetArrayElementAtIndex(0).intValue = 42;
        Assert.That(Choices(0), Does.Not.Contain(key));
        Assert.That(Call("GetUnavailableLabel", key), Is.EqualTo($"Unknown: {key}"));
        Assert.That(Keys.GetArrayElementAtIndex(0).stringValue, Is.EqualTo(key));
        Assert.That(Select(0, "unknown-replacement"), Is.False);
        Assert.That(Keys.GetArrayElementAtIndex(0).stringValue, Is.EqualTo(key));
        Assert.That(Select(0, SkillDataNameList.Damage), Is.True);
        Assert.That(Values.GetArrayElementAtIndex(0).intValue, Is.EqualTo(42));
    }

    [Test]
    public void ExistingDuplicateIsClearlyIdentifiedAndCanBeReplaced()
    {
        Assert.That(Add(), Is.True);
        Assert.That(Add(), Is.True);
        Keys.GetArrayElementAtIndex(0).stringValue = SkillDataNameList.Damage;
        Keys.GetArrayElementAtIndex(1).stringValue = SkillDataNameList.Damage;
        Values.GetArrayElementAtIndex(1).intValue = 9;
        Assert.That(Call("GetUnavailableLabel", SkillDataNameList.Damage), Is.EqualTo("Duplicate: damage"));
        Assert.That(Choices(1), Does.Not.Contain(SkillDataNameList.Damage));
        Assert.That(Select(1, SkillDataNameList.Burn), Is.True);
        Assert.That(Values.GetArrayElementAtIndex(1).intValue, Is.EqualTo(9));
    }

    [Test]
    public void UnityResolvesSkillDataFieldToSpecializedDictionaryDrawer()
    {
        var property = m_serialized.FindProperty("m_skillData");
        var utility = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.ScriptAttributeUtility");
        var getHandler = utility.GetMethod("GetHandler", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var handler = getHandler.Invoke(null, new object[] { property });
        var drawerProperty = handler.GetType().GetProperty("propertyDrawer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var drawer = drawerProperty.GetValue(handler);
        Assert.That(drawer, Is.Not.Null);
        Assert.That(drawer.GetType().Name, Is.EqualTo("SerializableDictionaryDrawer"));
        var isSkill = drawer.GetType().GetProperty("IsSkillData", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(isSkill.GetValue(drawer), Is.True);
    }

    [Test]
    public void OtherDictionariesDoNotUseSkillDataDropdown()
    {
        var other = ScriptableObject.CreateInstance<GenericDictionaryTestObject>();
        try
        {
            using var serialized = new SerializedObject(other);
            var property = serialized.FindProperty("data");
            var utility = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.ScriptAttributeUtility");
            var getHandler = utility.GetMethod("GetHandler", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var handler = getHandler.Invoke(null, new object[] { property });
            var drawerProperty = handler.GetType().GetProperty("propertyDrawer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var drawer = drawerProperty.GetValue(handler);
            Assert.That(drawer, Is.Not.Null);
            Assert.That(drawer.GetType().Name, Is.EqualTo("SerializableDictionaryDrawer"));
            var isSkill = drawer.GetType().GetProperty("IsSkillData", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(isSkill.GetValue(drawer), Is.False);
        }
        finally
        {
            Object.DestroyImmediate(other);
        }
    }

    [Test]
    public void AllKeysUsedPreventsAddingWithoutChangingEntries()
    {
        int count = Choices(-1).Length;
        Assert.That(count, Is.GreaterThan(0));
        for (int i = 0; i < count; i++)
        {
            Assert.That(Add(), Is.True);
            Values.GetArrayElementAtIndex(i).intValue = i + 1;
        }
        Assert.That(Choices(-1), Is.Empty);
        Assert.That(Add(), Is.False);
        Assert.That(Keys.arraySize, Is.EqualTo(count));
        Assert.That(Values.GetArrayElementAtIndex(count - 1).intValue, Is.EqualTo(count));
    }

    [Test]
    public void RemovingEntryKeepsOtherKeyValuePairsAndFreesKey()
    {
        Assert.That(Add(), Is.True);
        Assert.That(Select(0, SkillDataNameList.Damage), Is.True);
        Values.GetArrayElementAtIndex(0).intValue = 13;
        Assert.That(Add(), Is.True);
        Assert.That(Select(1, SkillDataNameList.Burn), Is.True);
        Values.GetArrayElementAtIndex(1).intValue = 27;

        Call("Remove", Keys, Values, 0);

        Assert.That(Keys.arraySize, Is.EqualTo(1));
        Assert.That(Keys.GetArrayElementAtIndex(0).stringValue, Is.EqualTo(SkillDataNameList.Burn));
        Assert.That(Values.GetArrayElementAtIndex(0).intValue, Is.EqualTo(27));
        Assert.That(Choices(-1), Does.Contain(SkillDataNameList.Damage));
    }

    [Test]
    public void SerializedEditsSupportUndo()
    {
        Undo.IncrementCurrentGroup();
        Assert.That(Add(), Is.True);
        Assert.That(Select(0, SkillDataNameList.Damage), Is.True);
        Values.GetArrayElementAtIndex(0).intValue = 13;
        m_serialized.ApplyModifiedProperties();
        Undo.FlushUndoRecordObjects();

        Undo.PerformUndo();
        m_serialized.Update();
        Assert.That(Keys.arraySize, Is.Zero);
        Assert.That(Values.arraySize, Is.Zero);
    }

    [Test]
    public void ChangesAndUnknownKeysSurviveAssetSaveAndReload()
    {
        Assert.That(Add(), Is.True);
        Assert.That(Select(0, SkillDataNameList.Damage), Is.True);
        Values.GetArrayElementAtIndex(0).intValue = 13;
        Assert.That(Add(), Is.True);
        Keys.GetArrayElementAtIndex(1).stringValue = "legacy-key";
        Values.GetArrayElementAtIndex(1).intValue = 27;
        m_serialized.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(m_assetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var loaded = AssetDatabase.LoadAssetAtPath<Activate>(m_assetPath);
        Assert.That(loaded.m_skillData[SkillDataNameList.Damage], Is.EqualTo(13));
        Assert.That(loaded.m_skillData["legacy-key"], Is.EqualTo(27));
    }

    [Test]
    public void FireBallKeysAndValuesRemainAvailable()
    {
        var fireball = AssetDatabase.LoadAssetAtPath<Activate>("Assets/Scriptable Objects/Skills/FireBall.asset");
        Assert.That(fireball, Is.Not.Null);
        Assert.That(fireball.m_skillData[SkillDataNameList.Damage], Is.EqualTo(3));
        Assert.That(fireball.m_skillData[SkillDataNameList.Burn], Is.EqualTo(2));
        Assert.That(fireball.m_skillData[SkillDataNameList.Cooldown], Is.EqualTo(1));
        var available = Choices(-1);
        Assert.That(available, Does.Contain(SkillDataNameList.Damage));
        Assert.That(available, Does.Contain(SkillDataNameList.Burn));
        Assert.That(available, Does.Contain(SkillDataNameList.Cooldown));
    }

    private SerializedProperty Keys => m_serialized.FindProperty("m_skillData").FindPropertyRelative("keys");
    private SerializedProperty Values => m_serialized.FindProperty("m_skillData").FindPropertyRelative("values");
    private string[] Choices(int index) => (string[])Call("GetChoices", Keys, index);
    private bool Select(int index, string key) => (bool)Call("TrySelect", Keys, index, key);
    private bool Add() => (bool)Call("TryAdd", Keys, Values);
    private object Call(string method, params object[] arguments) => m_editor.GetMethod(method).Invoke(null, arguments);
}

public sealed class GenericDictionaryTestObject : ScriptableObject
{
    public SerializableDictionary<string, int> data = new SerializableDictionary<string, int>();
}
