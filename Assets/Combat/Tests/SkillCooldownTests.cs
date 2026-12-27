using System.Collections.Generic;
using System.Reflection;
using GameUtility;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class SkillCooldownTests
{
    private GameObject m_statusObject;
    private GameObject m_teamObject;
    private GameObject m_menuObject;
    private GameObject m_casterObject;
    private GameObject m_targetObject;
    private GameObject m_secondTargetObject;
    private StatusManager m_status;
    private SkillMenuHandler m_menu;
    private UnitController m_caster;
    private UnitController m_target;
    private UnitController m_secondTarget;
    private Activate m_skill;
    private Activate m_otherSkill;
    private ApplyStatus m_effect;
    private Button m_button;
    private Button m_otherButton;

    [SetUp]
    public void SetUp()
    {
        m_statusObject = new GameObject("StatusManager");
        m_status = m_statusObject.AddComponent<StatusManager>();
        m_status.Initialize();
        m_teamObject = new GameObject("Team");
        typeof(PlayerTeamManager).GetProperty("Instance").SetValue(null, m_teamObject.AddComponent<PlayerTeamManager>());
        m_casterObject = new GameObject("Caster");
        m_targetObject = new GameObject("Target");
        m_secondTargetObject = new GameObject("SecondTarget");
        m_caster = m_casterObject.AddComponent<UnitController>();
        m_target = m_targetObject.AddComponent<UnitController>();
        m_secondTarget = m_secondTargetObject.AddComponent<UnitController>();
        m_skill = ScriptableObject.CreateInstance<Activate>();
        m_skill.name = "Fire";
        m_skill.m_skillData = new SerializableDictionary<string, int>();
        m_effect = ScriptableObject.CreateInstance<ApplyStatus>();
        m_skill.m_skillEffectList = new List<BaseSkillEffect> { m_effect };
        m_otherSkill = ScriptableObject.CreateInstance<Activate>();
        m_otherSkill.name = "Other";
        typeof(UnitController).GetField("m_lstSkills", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(m_caster, new BaseSkill[] { m_skill, m_otherSkill });
        m_menuObject = new GameObject("Menu", typeof(Canvas));
        m_menu = m_menuObject.AddComponent<SkillMenuHandler>();
        m_menu.Awake();
        m_button = CreateButton("First");
        m_otherButton = CreateButton("Second");
        m_menu.m_SkillButton = new[] { m_button, m_otherButton };
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(m_menuObject);
        Object.DestroyImmediate(m_statusObject);
        if (EventManager.Instance != null)
        {
            Object.DestroyImmediate(EventManager.Instance.gameObject);
        }
        Object.DestroyImmediate(m_teamObject);
        Object.DestroyImmediate(m_casterObject);
        Object.DestroyImmediate(m_targetObject);
        Object.DestroyImmediate(m_secondTargetObject);
        Object.DestroyImmediate(m_skill);
        Object.DestroyImmediate(m_otherSkill);
        Object.DestroyImmediate(m_effect);
        typeof(PlayerTeamManager).GetProperty("Instance").SetValue(null, null);
        typeof(SkillMenuHandler).GetField("m_Instance", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
    }

    [Test]
    public void DirectCooldownAffectsCasterAndTargetStatusRemainsTargeted()
    {
        m_skill.m_skillData[SkillDataNameList.Cooldown] = 3;
        m_skill.m_skillData[SkillDataNameList.Poison] = 2;
        m_skill.Execute(m_caster, m_target, m_skill);

        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.EqualTo(3));
        Assert.That(m_status.GetSkillStackCount(m_target, StatusTypes.Cooldown, m_skill), Is.Zero);
        Assert.That(m_status.GetStackCount(m_target, StatusTypes.Poison), Is.EqualTo(2));
        Assert.That(m_status.GetStackCount(m_caster, StatusTypes.Poison), Is.Zero);
        Assert.That(m_status.CanActivateSkill(m_caster, m_skill), Is.False);
        Assert.That(m_status.CanActivateSkill(m_caster, m_otherSkill), Is.True);
    }

    [Test]
    public void MenuShowsPerSkillCooldownAndRestoresAfterAffectedTurns()
    {
        m_status.ApplyStatusEffect(m_caster, StatusTypes.Cooldown, 2, m_skill);
        m_menu.DisplaySkillMenu(m_caster);
        AssertButton(m_button, false, "Fire (Cooldown: 2)");
        AssertButton(m_otherButton, true, "Other");

        StartTurn(m_target);
        AssertButton(m_button, false, "Fire (Cooldown: 2)");
        StartTurn(m_caster);
        AssertButton(m_button, false, "Fire (Cooldown: 1)");
        StartTurn(m_caster);
        AssertButton(m_button, true, "Fire");
        AssertButton(m_otherButton, true, "Other");
    }

    [Test]
    public void MultipleTargetsApplyOneCooldownAndTargetEffectsToEach()
    {
        m_skill.m_skillData[SkillDataNameList.Cooldown] = 2;
        m_skill.m_skillData[SkillDataNameList.Poison] = 3;
        m_menu.DisplaySkillMenu(m_caster);
        Execute(m_target, m_secondTarget);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.EqualTo(2));
        Assert.That(m_status.GetStackCount(m_target, StatusTypes.Poison), Is.EqualTo(3));
        Assert.That(m_status.GetStackCount(m_secondTarget, StatusTypes.Poison), Is.EqualTo(3));
        AssertButton(m_button, false, "Fire (Cooldown: 2)");
        AssertButton(m_otherButton, true, "Other");
    }

    [Test]
    public void UsageCooldownCountsActivationsNotTargetsAndDoesNotStackThreshold()
    {
        m_skill.m_skillData[SkillDataNameList.UsageCooldown] = 2;
        m_skill.m_skillData[SkillDataNameList.Cooldown] = 3;
        m_menu.HideSkillMenu();
        Execute(m_target, m_secondTarget);
        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.False);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Usage_Cooldown, m_skill), Is.EqualTo(2));
        Assert.That(m_status.GetStackCount(m_target, StatusTypes.Usage_Cooldown), Is.Zero);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.Zero);
        Execute(m_target, m_secondTarget);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Usage_Cooldown, m_skill), Is.Zero);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.EqualTo(3));
        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.False);
        m_menu.DisplaySkillMenu(m_caster);
        AssertButton(m_button, false, "Fire (Cooldown: 3)");
    }

    [Test]
    public void DelayedCooldownExpiresAndStartsFreshUsageCycle()
    {
        m_skill.m_skillData[SkillDataNameList.UsageCooldown] = 2;
        m_skill.m_skillData[SkillDataNameList.Cooldown] = 2;
        m_menu.DisplaySkillMenu(m_caster);
        Execute(m_target, m_secondTarget);
        AssertButton(m_button, true, "Fire");
        Execute(m_target, m_secondTarget);
        AssertButton(m_button, false, "Fire (Cooldown: 2)");
        StartTurn(m_caster);
        StartTurn(m_caster);
        AssertButton(m_button, true, "Fire");
        Execute(m_target, m_secondTarget);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.Zero);
        Execute(m_target, m_secondTarget);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.EqualTo(2));
    }

    [Test]
    public void CancelledActivationDoesNotAdvanceUsageCounter()
    {
        m_skill.m_skillData[SkillDataNameList.UsageCooldown] = 2;
        m_skill.m_skillData[SkillDataNameList.Cooldown] = 3;
        Execute(m_target);
        System.Action<SkillActivationEventMessage> cancel = message => message.Cancel();
        EventManager.Register(EventNames.BeforeSkillActivate, new GameUtility.EventHandler<SkillActivationEventMessage>(cancel));
        Execute(m_target);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.Zero);
        EventManager.Unregister(EventNames.BeforeSkillActivate, cancel);
        Execute(m_target);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.EqualTo(3));
    }

    [Test]
    public void InvalidConfigurationDoesNotAdvanceAnExistingUsageCounter()
    {
        m_skill.m_skillData[SkillDataNameList.UsageCooldown] = 2;
        m_skill.m_skillData[SkillDataNameList.Cooldown] = 3;
        Execute(m_target);
        m_skill.m_skillData[SkillDataNameList.Cooldown] = 0;
        LogAssert.Expect(LogType.Error, "Skill Fire has an invalid or ambiguous cooldown configuration.");
        Execute(m_target, m_secondTarget);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.Zero);
        m_skill.m_skillData[SkillDataNameList.Cooldown] = 3;
        Execute(m_target);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.EqualTo(3));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ObsoleteDurationIsReportedAndNeverApplied(bool hasCurrentDuration)
    {
        m_skill.m_skillData[SkillDataNameList.UsageCooldown] = 2;
        m_skill.m_skillData["usagecooldownduration"] = 3;
        if (hasCurrentDuration)
        {
            m_skill.m_skillData[SkillDataNameList.Cooldown] = 3;
        }
        LogAssert.Expect(LogType.Error, "Skill Fire has obsolete usagecooldownduration data; migrate it to cooldown before use.");
        Execute(m_target, m_secondTarget);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.Zero);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Usage_Cooldown, m_skill), Is.Zero);
    }

    [Test]
    public void FireBallAssetRetainsImmediateCooldownAndTargetBurn()
    {
        var fireball = AssetDatabase.LoadAssetAtPath<Activate>("Assets/Scriptable Objects/Skills/FireBall.asset");
        Assert.That(fireball, Is.Not.Null);
        m_effect.Execute(m_caster, m_target, fireball.m_skillData, fireball);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, fireball), Is.EqualTo(1));
        Assert.That(m_status.GetStackCount(m_target, StatusTypes.Burn), Is.EqualTo(2));
    }

    [Test]
    public void SavedSkillAssetsHaveValidCurrentCooldownConfiguration()
    {
        var problems = new List<string>();
        int skillCount = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:BaseSkill", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is not BaseSkill skill)
                {
                    continue;
                }
                skillCount++;
                using var serialized = new SerializedObject(skill);
                var data = serialized.FindProperty("m_skillData");
                var keys = data.FindPropertyRelative("keys");
                var values = data.FindPropertyRelative("values");
                if (keys.arraySize != values.arraySize)
                {
                    problems.Add($"{path}: mismatched skill data keys and values");
                    continue;
                }
                var found = new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < keys.arraySize; i++)
                {
                    string key = keys.GetArrayElementAtIndex(i).stringValue;
                    if (key == "") continue;
                    if (string.Equals(key, "usagecooldownduration", System.StringComparison.OrdinalIgnoreCase))
                    {
                        problems.Add($"{path}: obsolete usagecooldownduration requires migration");
                    }
                    if ((string.Equals(key, SkillDataNameList.Cooldown, System.StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(key, SkillDataNameList.UsageCooldown, System.StringComparison.OrdinalIgnoreCase)) &&
                        !found.TryAdd(key, values.GetArrayElementAtIndex(i).intValue))
                    {
                        problems.Add($"{path}: duplicate cooldown key {key}");
                    }
                }
                bool hasCooldown = found.TryGetValue(SkillDataNameList.Cooldown, out int duration);
                bool hasUsage = found.TryGetValue(SkillDataNameList.UsageCooldown, out int uses);
                if ((hasCooldown && duration <= 0) || (hasUsage && (uses <= 0 || !hasCooldown)))
                {
                    problems.Add($"{path}: invalid cooldown configuration");
                }
            }
        }
        Assert.That(skillCount, Is.GreaterThan(0), "No skill assets were inspected.");
        Assert.That(problems, Is.Empty, string.Join("\n", problems));
    }

    [TestCase("missing-duration")]
    [TestCase("zero-duration")]
    [TestCase("negative-uses")]
    [TestCase("duplicate-case")]
    public void InvalidConfigurationReportsErrorWithoutApplyingCooldown(string scenario)
    {
        m_skill.m_skillData[SkillDataNameList.Poison] = 2;
        switch (scenario)
        {
            case "missing-duration": m_skill.m_skillData[SkillDataNameList.UsageCooldown] = 2; break;
            case "zero-duration": m_skill.m_skillData[SkillDataNameList.Cooldown] = 0; break;
            case "negative-uses":
                m_skill.m_skillData[SkillDataNameList.Cooldown] = 2;
                m_skill.m_skillData[SkillDataNameList.UsageCooldown] = -1;
                break;
            case "duplicate-case":
                m_skill.m_skillData[SkillDataNameList.Cooldown] = 2;
                m_skill.m_skillData["Cooldown"] = 3;
                break;
        }
        LogAssert.Expect(LogType.Error, "Skill Fire has an invalid or ambiguous cooldown configuration.");
        Execute(m_target, m_secondTarget);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.Zero);
        Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Usage_Cooldown, m_skill), Is.Zero);
        Assert.That(m_status.GetStackCount(m_target, StatusTypes.Poison), Is.EqualTo(2));
        Assert.That(m_status.GetStackCount(m_secondTarget, StatusTypes.Poison), Is.EqualTo(2));
    }

    [Test]
    public void UsageTriggeredCooldownRefreshesVisibleMenuAfterActivation()
    {
        m_skill.m_skillData[SkillDataNameList.UsageCooldown] = 1;
        m_skill.m_skillData[SkillDataNameList.Cooldown] = 4;
        m_menu.DisplaySkillMenu(m_caster);
        Execute(m_target, m_secondTarget);
        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.True);
        AssertButton(m_button, false, "Fire (Cooldown: 4)");
        AssertButton(m_otherButton, true, "Other");
    }

    [Test]
    public void FreezeStillBlocksExecutionWithoutChangingCooldownButtonAppearance()
    {
        m_skill.m_skillData[SkillDataNameList.Poison] = 2;
        m_status.ApplyStatusEffect(m_caster, StatusTypes.Freeze, 1);
        m_menu.DisplaySkillMenu(m_caster);
        AssertButton(m_button, true, "Fire");
        Execute(m_target);
        Assert.That(m_status.GetStackCount(m_target, StatusTypes.Poison), Is.Zero);
        Assert.That(m_status.GetStackCount(m_caster, StatusTypes.Freeze), Is.EqualTo(1));
    }

    [Test]
    public void StaleClickAndConfirmationCannotCastWhileOnCooldown()
    {
        m_skill.m_skillData[SkillDataNameList.Poison] = 2;
        m_menu.DisplaySkillMenu(m_caster);
        m_status.ApplyStatusEffect(m_caster, StatusTypes.Cooldown, 1, m_skill);
        int requests = 0;
        EventManager.Register(EventNames.RequestTarget, new GameUtility.EventHandler<TargetRequestEventData>(_ => requests++));
        m_button.onClick.Invoke();
        Execute(m_target);
        Assert.That(requests, Is.Zero);
        Assert.That(m_status.GetStackCount(m_target, StatusTypes.Poison), Is.Zero);
        AssertButton(m_button, false, "Fire (Cooldown: 1)");
    }

    [Test]
    public void ConditionalChildCooldownKeepsSourceSkill()
    {
        var conditional = ScriptableObject.CreateInstance<ConditionalEffect>();
        try
        {
            conditional.AddBaseEffect(m_effect);
            m_skill.m_skillEffectList = new List<BaseSkillEffect> { conditional };
            m_skill.m_skillData[SkillDataNameList.Cooldown] = 2;
            Execute(m_target, m_secondTarget);
            Assert.That(m_status.GetSkillStackCount(m_caster, StatusTypes.Cooldown, m_skill), Is.EqualTo(2));
        }
        finally
        {
            Object.DestroyImmediate(conditional);
        }
    }

    private void Execute(params UnitController[] targets)
    {
        typeof(SkillMenuHandler).GetMethod("ExecuteSkill", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(m_menu, new object[] { m_skill, m_caster, new List<UnitController>(targets) });
    }

    private static void StartTurn(UnitController unit)
    {
        EventManager.TriggerEventImmediate(EventNames.BeforeTurnStart, new TurnEventMessage(unit));
        EventManager.TriggerEventImmediate(EventNames.AfterTurnStart, new TurnEventMessage(unit));
    }

    private Button CreateButton(string name)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Button));
        obj.transform.SetParent(m_menuObject.transform);
        var label = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
        label.transform.SetParent(obj.transform);
        label.AddComponent<TextMeshProUGUI>();
        return obj.GetComponent<Button>();
    }

    private static void AssertButton(Button button, bool interactable, string text)
    {
        Assert.That(button.interactable, Is.EqualTo(interactable));
        Assert.That(button.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo(text));
    }
}
