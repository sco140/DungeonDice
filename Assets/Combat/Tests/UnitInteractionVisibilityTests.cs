using System;
using System.Collections.Generic;
using System.Reflection;
using GameUtility;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class UnitInteractionVisibilityTests
{
    private GameObject m_leftObject;
    private GameObject m_rightObject;
    private GameObject m_menuObject;
    private GameObject m_interactionObject;
    private GameObject m_teamObject;
    private GameObject m_unitObject;
    private GameObject m_enemyTeamObject;
    private GameObject m_enemyUnitObject;
    private UnitInteractionHandler m_interaction;
    private SkillMenuHandler m_menu;
    private Button m_leftButton;
    private Button m_rightButton;
    private UnitController m_unit;
    private VisibilityTestSkill m_skill;
    private Button m_skillButton;
    private BaseCharacters m_character;
    private ResourceDice m_die;

    [SetUp]
    public void SetUp()
    {
        ResetOwner();
        m_leftObject = CreateButton("Left");
        m_rightObject = CreateButton("Right");
        m_leftButton = m_leftObject.GetComponent<Button>();
        m_rightButton = m_rightObject.GetComponent<Button>();
        Invoke(m_leftObject.AddComponent<LeftSideButtonHandler>(), "Awake");
        Invoke(m_rightObject.AddComponent<RightSideButtonHandler>(), "Awake");

        m_menuObject = new GameObject("SkillMenu", typeof(Canvas));
        m_menu = m_menuObject.AddComponent<SkillMenuHandler>();
        m_menu.Awake();
        m_menu.HideSkillMenu();

        m_unitObject = new GameObject("Unit");
        m_unit = m_unitObject.AddComponent<VisibilityTestUnitController>();
        m_unit.m_objSkillMenuPosition = m_unitObject;
        typeof(UnitController).GetField("m_lstSkills", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(m_unit, Array.Empty<BaseSkill>());

        m_teamObject = new GameObject("Team");
        var team = m_teamObject.AddComponent<PlayerTeamManager>();
        typeof(PlayerTeamManager).GetProperty("Instance").SetValue(null, team);
        typeof(TeamManager).GetField("m_Units", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(team, new[] { m_unit });

        m_interactionObject = new GameObject("Interaction");
        m_interaction = m_interactionObject.AddComponent<UnitInteractionHandler>();
        var gameManager = m_interactionObject.AddComponent<CombatManager>();
        typeof(CombatManager).GetProperty("Instance").SetValue(null, gameManager);
        Invoke(m_interaction, "Start");
    }

    [TearDown]
    public void TearDown()
    {
        m_interaction.OnDestroy();
        Invoke(m_interactionObject.GetComponent<CombatManager>(), "OnDestroy");
        Object.DestroyImmediate(m_interactionObject);
        Object.DestroyImmediate(m_character);
        Object.DestroyImmediate(m_die);
        Object.DestroyImmediate(m_leftObject);
        Object.DestroyImmediate(m_rightObject);
        Object.DestroyImmediate(m_menuObject);
        Object.DestroyImmediate(m_teamObject);
        Object.DestroyImmediate(m_unitObject);
        if (m_enemyTeamObject != null) Object.DestroyImmediate(m_enemyTeamObject);
        if (m_enemyUnitObject != null) Object.DestroyImmediate(m_enemyUnitObject);
        if (m_skill != null)
        {
            Object.DestroyImmediate(m_skill);
        }
        typeof(PlayerTeamManager).GetProperty("Instance").SetValue(null, null);
        typeof(SkillMenuHandler).GetField("m_Instance", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
        ResetOwner();
        if (EventManager.Instance != null)
        {
            Object.DestroyImmediate(EventManager.Instance.gameObject);
        }
    }

    [Test]
    public void RepeatedUnitInteractionsShowCancelAndCancelClosesSkillMenu()
    {
        EventManager.TriggerEventImmediate(EventNames.ConfirmBtnSetup);
        Assert.That(m_leftObject.activeSelf, Is.False);
        ClickUnit();
        ClickUnit();
        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.True);
        Assert.That(m_leftObject.activeSelf, Is.True);
        Assert.That(ListenerCount(EventNames.CancelClicked), Is.EqualTo(1));
        Assert.That(m_leftObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("Cancel"));

        m_leftButton.onClick.Invoke();

        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.False);
        Assert.That(m_leftObject.activeSelf, Is.False);
        Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("Confirm"));
        ClickUnit();
        Assert.That(m_leftObject.activeSelf, Is.True);
        Assert.That(m_leftButton.interactable, Is.True);
    }

    [Test]
    public void UnitWithoutSkillsDoesNotShowCancel()
    {
        typeof(UnitController).GetField("m_lstSkills", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(m_unit, null);
        ClickUnit();
        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.False);
        Assert.That(m_leftObject.activeSelf, Is.False);
    }

    [Test]
    public void CancelTargetRequestClearsWithoutExecutingCallback()
    {
        int callbacks = 0;
        m_interaction.RequestTarget(Request(true, _ => callbacks++));
        Assert.That(m_leftObject.activeSelf, Is.True);
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.SELECT_TARGET));

        m_leftButton.onClick.Invoke();

        Assert.That(m_leftObject.activeSelf, Is.False);
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
        Assert.That(callbacks, Is.Zero);
    }

    [Test]
    public void CancelTargetSelectionReturnsToEndTurnAndClearsSelectionAndHighlights()
    {
        int callbacks = 0;
        int endTurns = 0;
        int confirms = 0;
        EventManager.Register(EventNames.EndTurn, new GameUtility.EventHandler(() => endTurns++));
        EventManager.Register(EventNames.Confirm, new GameUtility.EventHandler(() => confirms++));
        var secondObject = new GameObject("SecondUnit");
        try
        {
            var secondUnit = secondObject.AddComponent<VisibilityTestUnitController>();
            typeof(TeamManager).GetField("m_Units", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(PlayerTeamManager.Instance, new UnitController[] { m_unit, secondUnit });
            m_interaction.RequestTarget(Request(false, _ => callbacks++));
            ClickUnit();
            Assert.That(((VisibilityTestUnitController)m_unit).Highlighted, Is.False);
            Assert.That(secondUnit.Highlighted, Is.True);
            Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("Confirm"));

            m_leftButton.onClick.Invoke();

            Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
            Assert.That(m_leftObject.activeSelf, Is.False);
            Assert.That(secondUnit.Highlighted, Is.False);
            Assert.That(typeof(UnitInteractionHandler).GetField("m_currentTargetRequest", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(m_interaction), Is.Null);
            Assert.That((List<UnitController>)typeof(UnitInteractionHandler).GetField("m_lstSelectedTargets", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(m_interaction), Is.Empty);
            Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("End Turn"));
            Assert.That(m_rightButton.interactable, Is.True);
            m_rightButton.onClick.Invoke();
            Assert.That(endTurns, Is.EqualTo(1));
            Assert.That(confirms, Is.Zero);
            Assert.That(callbacks, Is.Zero);
            Assert.That(m_rightButton.interactable, Is.False);
        }
        finally
        {
            Object.DestroyImmediate(secondObject);
        }
    }

    [Test]
    public void CancelTargetSelectionWhileLockedKeepsEndTurnDisabledUntilFinalRelease()
    {
        m_interaction.RequestTarget(Request(false, _ => Assert.Fail("Canceled request completed.")));
        var first = new SideButtonInputLock();
        var second = new SideButtonInputLock();
        first.Acquire();
        second.Acquire();

        // A cancel event may already be in flight when another system acquires a lock.
        EventManager.TriggerEventImmediate(EventNames.CancelClicked);

        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
        Assert.That(m_leftObject.activeSelf, Is.False);
        Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("End Turn"));
        Assert.That(m_rightButton.interactable, Is.False);
        first.Release();
        Assert.That(m_rightButton.interactable, Is.False);
        second.Release();
        Assert.That(m_rightButton.interactable, Is.True);
    }

    [Test]
    public void ConfirmCompletesRequestAndHidesCancel()
    {
        List<UnitController> targets = null;
        m_interaction.RequestTarget(Request(false, selected => targets = selected));
        ClickUnit();

        m_rightButton.onClick.Invoke();

        Assert.That(targets, Is.EqualTo(new[] { m_unit }));
        Assert.That(m_leftObject.activeSelf, Is.False);
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
        Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("End Turn"));
        Assert.That(m_rightButton.interactable, Is.True);
    }

    [Test]
    public void ConfirmRestoresEndTurnBeforeCallbackAndEndTurnClickDispatches()
    {
        int endTurns = 0;
        int confirms = 0;
        EventManager.Register(EventNames.EndTurn, new GameUtility.EventHandler(() => endTurns++));
        EventManager.Register(EventNames.Confirm, new GameUtility.EventHandler(() => confirms++));
        m_interaction.RequestTarget(Request(true, _ =>
        {
            Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
            Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("End Turn"));
            Assert.That(m_rightButton.interactable, Is.True);
        }));
        ClickUnit();
        m_rightButton.onClick.Invoke();
        m_rightButton.onClick.Invoke();
        Assert.That(confirms, Is.EqualTo(1));
        Assert.That(endTurns, Is.EqualTo(1));
        Assert.That(m_rightButton.interactable, Is.False);
    }

    [Test]
    public void CallbackCanStartAnotherTargetRequestAfterConfirmation()
    {
        int nextCallbacks = 0;
        m_interaction.RequestTarget(Request(true, _ =>
        {
            Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("End Turn"));
            m_interaction.RequestTarget(Request(true, selected => nextCallbacks++));
        }));
        ClickUnit();
        m_rightButton.onClick.Invoke();
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.SELECT_TARGET));
        Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("Confirm"));
        Assert.That(m_rightButton.interactable, Is.True);
        ClickUnit();
        m_rightButton.onClick.Invoke();
        Assert.That(nextCallbacks, Is.EqualTo(1));
    }

    [Test]
    public void ConfirmWhileLockedRestoresDesiredEndTurnWithoutEnablingIt()
    {
        bool callbackCalled = false;
        m_interaction.RequestTarget(Request(true, _ =>
        {
            callbackCalled = true;
            Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("End Turn"));
            Assert.That(m_rightButton.interactable, Is.False);
        }));
        var first = new SideButtonInputLock();
        var second = new SideButtonInputLock();
        first.Acquire();
        second.Acquire();
        EventManager.TriggerEventImmediate(EventNames.Confirm);
        Assert.That(callbackCalled, Is.True);
        Assert.That(m_rightButton.interactable, Is.False);
        first.Release();
        Assert.That(m_rightButton.interactable, Is.False);
        second.Release();
        Assert.That(m_rightButton.interactable, Is.True);
    }

    [Test]
    public void ReachingTargetLimitWaitsForConfirm()
    {
        List<UnitController> targets = null;
        int callbacks = 0;
        m_interaction.RequestTarget(Request(true, selected => { targets = selected; callbacks++; }));

        ClickUnit();

        Assert.That(callbacks, Is.Zero);
        Assert.That(targets, Is.Null);
        Assert.That(m_leftObject.activeSelf, Is.True);
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.SELECT_TARGET));
        Assert.That(((VisibilityTestUnitController)m_unit).Highlighted, Is.False);
        m_rightButton.onClick.Invoke();
        Assert.That(callbacks, Is.EqualTo(1));
        Assert.That(targets, Is.EqualTo(new[] { m_unit }));
        Assert.That(m_leftObject.activeSelf, Is.False);
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
    }

    [Test]
    public void TargetLimitRejectsAdditionalUnitAndAllowsDeselectionAndReplacement()
    {
        var secondObject = new GameObject("SecondUnit");
        var thirdObject = new GameObject("ThirdUnit");
        try
        {
            var first = (VisibilityTestUnitController)m_unit;
            var second = secondObject.AddComponent<VisibilityTestUnitController>();
            var third = thirdObject.AddComponent<VisibilityTestUnitController>();
            typeof(TeamManager).GetField("m_Units", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(PlayerTeamManager.Instance, new UnitController[] { first, second, third });
            List<UnitController> targets = null;
            m_interaction.RequestTarget(new TargetRequestEventData(2, false, TargetScope.ALLY, TargetType.MULTI,
                selected => targets = selected));

            ClickUnit(0);
            ClickUnit(1);
            ClickUnit(2);
            Assert.That(targets, Is.Null);
            Assert.That(first.Highlighted, Is.False);
            Assert.That(second.Highlighted, Is.False);
            Assert.That(third.Highlighted, Is.True);
            Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.SELECT_TARGET));

            ClickUnit(0);
            Assert.That(first.Highlighted, Is.True);
            ClickUnit(2);
            Assert.That(third.Highlighted, Is.False);
            Assert.That(targets, Is.Null);
            m_rightButton.onClick.Invoke();

            Assert.That(targets, Is.EqualTo(new UnitController[] { second, third }));
            Assert.That(first.Highlighted, Is.False);
            Assert.That(second.Highlighted, Is.False);
            Assert.That(third.Highlighted, Is.False);
        }
        finally
        {
            Object.DestroyImmediate(secondObject);
            Object.DestroyImmediate(thirdObject);
        }
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void NonpositiveTargetLimitIsRejectedWithoutReplacingActiveRequest(int limit)
    {
        List<UnitController> targets = null;
        var invalid = new TargetRequestEventData(limit, false, TargetScope.ALLY, TargetType.MULTI,
            _ => Assert.Fail("Invalid request completed."));
        LogAssert.Expect(LogType.Error, "Target requests require a positive maximum target count.");
        m_interaction.RequestTarget(invalid);
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
        Assert.That(m_leftObject.activeSelf, Is.False);

        m_interaction.RequestTarget(Request(true, selected => targets = selected));
        ClickUnit();
        LogAssert.Expect(LogType.Error, "Target requests require a positive maximum target count.");
        m_interaction.RequestTarget(invalid);
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.SELECT_TARGET));
        Assert.That(m_leftObject.activeSelf, Is.True);
        Assert.That(((VisibilityTestUnitController)m_unit).Highlighted, Is.False);
        m_rightButton.onClick.Invoke();
        Assert.That(targets, Is.EqualTo(new[] { m_unit }));
    }

    [Test]
    public void EnemyInspectionShowsDisabledSkillAndRejectsForcedExecution()
    {
        SetupSkill();
        var enemy = SetupEnemy();
        typeof(UnitController).GetField("m_lstSkills", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(enemy, new BaseSkill[] { m_skill, m_skill });
        var secondObject = CreateButton("Second Enemy Skill");
        secondObject.transform.SetParent(m_menuObject.transform);
        var secondButton = secondObject.GetComponent<Button>();
        m_menu.m_SkillButton[1] = secondButton;
        typeof(TeamManager).GetField("m_red", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(EnemyTeamManager.Instance, 3);
        typeof(TeamManager).GetField("m_blue", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(EnemyTeamManager.Instance, 2);
        AddMana(3, 2, 0);

        ClickEnemy();

        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.True);
        Assert.That(m_skillButton.gameObject.activeSelf, Is.True);
        Assert.That(secondButton.gameObject.activeSelf, Is.True);
        Assert.That(m_skillButton.interactable, Is.False);
        Assert.That(secondButton.interactable, Is.False);
        Assert.That(m_skillButton.GetComponentInChildren<TextMeshProUGUI>().text, Is.EqualTo("Test Skill"));
        m_skillButton.onClick.Invoke();
        secondButton.onClick.Invoke();
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
        LogAssert.Expect(LogType.Warning, "The player cannot execute an enemy's skill.");
        Invoke(m_menu, "ExecuteSkill", m_skill, enemy, new List<UnitController> { m_unit });
        Assert.That(m_skill.Executions, Is.Zero);
        Assert.That(PlayerTeamManager.Instance.GetResources(), Is.EqualTo(Tuple.Create(3, 2, 0)));
        Assert.That(EnemyTeamManager.Instance.GetResources(), Is.EqualTo(Tuple.Create(3, 2, 0)));
    }

    [Test]
    public void SwitchingUnitsReplacesCallbacksAndRestoresPlayerSkillButtons()
    {
        SetupSkill();
        SetupEnemy();
        var secondObject = CreateButton("Second Skill");
        secondObject.transform.SetParent(m_menuObject.transform);
        var secondButton = secondObject.GetComponent<Button>();
        m_menu.m_SkillButton[1] = secondButton;
        typeof(UnitController).GetField("m_lstSkills", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(m_unit, new BaseSkill[] { m_skill, m_skill });
        AddMana(3, 2, 0);

        ClickUnit();
        Assert.That(m_skillButton.interactable, Is.True);
        Assert.That(secondButton.gameObject.activeSelf, Is.True);
        ClickEnemy();
        Assert.That(m_skillButton.interactable, Is.False);
        Assert.That(secondButton.gameObject.activeSelf, Is.False);
        secondButton.onClick.Invoke();
        m_skillButton.onClick.Invoke();
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
        ClickUnit();
        Assert.That(m_skillButton.interactable, Is.True);
        Assert.That(secondButton.gameObject.activeSelf, Is.True);
        m_skillButton.onClick.Invoke();
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.SELECT_TARGET));
        ClickUnit();
        m_rightButton.onClick.Invoke();
        Assert.That(m_skill.Executions, Is.EqualTo(1));
        Assert.That(m_skill.LastCaster, Is.SameAs(m_unit));
        Assert.That(PlayerTeamManager.Instance.GetResources(), Is.EqualTo(Tuple.Create(1, 1, 0)));
    }

    [Test]
    public void EnemyCooldownRefreshUpdatesLabelButNeverEnablesButton()
    {
        var statusObject = new GameObject("StatusManager");
        var status = statusObject.AddComponent<StatusManager>();
        status.Initialize();
        try
        {
            SetupSkill();
            var enemy = SetupEnemy();
            status.ApplyStatusEffect(enemy, StatusTypes.Cooldown, 1, m_skill);
            ClickEnemy();
            Assert.That(m_skillButton.interactable, Is.False);
            Assert.That(m_skillButton.GetComponentInChildren<TextMeshProUGUI>().text, Is.EqualTo("Test Skill (Cooldown: 1)"));
            EventManager.TriggerEventImmediate(EventNames.BeforeTurnStart, new TurnEventMessage(enemy));
            EventManager.TriggerEventImmediate(EventNames.AfterTurnStart, new TurnEventMessage(enemy));
            Assert.That(m_skillButton.interactable, Is.False);
            Assert.That(m_skillButton.GetComponentInChildren<TextMeshProUGUI>().text, Is.EqualTo("Test Skill"));
            m_skillButton.onClick.Invoke();
            Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
        }
        finally
        {
            Object.DestroyImmediate(statusObject);
        }
    }

    [Test]
    public void EnemyClickDuringTargetSelectionSelectsEnemyInsteadOfOpeningInspection()
    {
        SetupSkill();
        var enemy = SetupEnemy();
        List<UnitController> selected = null;
        m_interaction.RequestTarget(new TargetRequestEventData(1, true, TargetScope.ENEMY, TargetType.SINGLE,
            targets => selected = targets));
        Assert.That(enemy.IsHighlighted, Is.True);

        ClickEnemy();

        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.SELECT_TARGET));
        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.False);
        Assert.That(enemy.IsHighlighted, Is.False);
        m_rightButton.onClick.Invoke();
        Assert.That(selected, Is.EqualTo(new[] { enemy }));
    }

    [Test]
    public void InsufficientManaKeepsSkillMenuOpenWithoutRequestOrSpending()
    {
        SetupSkill();
        AddMana(1, 1, 0);
        ClickUnit();
        LogAssert.Expect(LogType.Warning, "Not enough mana to use Test Skill.");
        m_skillButton.onClick.Invoke();
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.True);
        Assert.That(m_leftObject.activeSelf, Is.True);
        Assert.That(m_skillButton.GetComponentInChildren<TextMeshProUGUI>().text, Is.EqualTo("Not enough mana"));
        Assert.That(PlayerTeamManager.Instance.GetResources(), Is.EqualTo(Tuple.Create(1, 1, 0)));
        Assert.That(m_skill.Executions, Is.Zero);
        AddMana(1, 0, 0);
        m_skillButton.onClick.Invoke();
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.SELECT_TARGET));
        Assert.That(m_skillButton.GetComponentInChildren<TextMeshProUGUI>().text, Is.EqualTo("Test Skill"));
        Assert.That(PlayerTeamManager.Instance.GetResources(), Is.EqualTo(Tuple.Create(2, 1, 0)));
    }

    [Test]
    public void AffordableSkillSpendsOnlyOnConfirmAndExecutesOnce()
    {
        SetupSkill();
        AddMana(3, 2, 1);
        ClickUnit();
        m_skillButton.onClick.Invoke();
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.SELECT_TARGET));
        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.False);
        Assert.That(PlayerTeamManager.Instance.GetResources(), Is.EqualTo(Tuple.Create(3, 2, 1)));
        ClickUnit();
        m_rightButton.onClick.Invoke();
        Assert.That(PlayerTeamManager.Instance.GetResources(), Is.EqualTo(Tuple.Create(1, 1, 1)));
        Assert.That(m_skill.Executions, Is.EqualTo(1));
        Assert.That(m_skill.LastTarget, Is.SameAs(m_unit));
    }

    [Test]
    public void ConfirmedCooldownSkillKeepsMenuHiddenUntilReopened()
    {
        var statusObject = new GameObject("StatusManager");
        var status = statusObject.AddComponent<StatusManager>();
        status.Initialize();
        var skill = ScriptableObject.CreateInstance<Activate>();
        var effect = ScriptableObject.CreateInstance<ApplyStatus>();
        try
        {
            SetupSkill();
            skill.name = "Cooldown Skill";
            skill.m_maxTargetNumber = 1;
            skill.m_targetScope = TargetScope.ALLY;
            skill.m_skillData = new SerializableDictionary<string, int> { { SkillDataNameList.Cooldown, 2 } };
            skill.m_skillEffectList = new List<BaseSkillEffect> { effect };
            typeof(UnitController).GetField("m_lstSkills", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(m_unit, new BaseSkill[] { skill });
            ClickUnit();
            m_skillButton.onClick.Invoke();
            Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.False);
            ClickUnit();
            m_rightButton.onClick.Invoke();
            Assert.That(status.GetSkillStackCount(m_unit, StatusTypes.Cooldown, skill), Is.EqualTo(2));
            Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.False);
            ClickUnit();
            Assert.That(m_skillButton.interactable, Is.False);
            Assert.That(m_skillButton.GetComponentInChildren<TextMeshProUGUI>().text, Is.EqualTo("Cooldown Skill (Cooldown: 2)"));
        }
        finally
        {
            Object.DestroyImmediate(statusObject);
            Object.DestroyImmediate(skill);
            Object.DestroyImmediate(effect);
        }
    }

    [Test]
    public void CooldownAppliedDuringTargetingBlocksConfirmationWithoutSpendingMana()
    {
        var statusObject = new GameObject("StatusManager");
        var status = statusObject.AddComponent<StatusManager>();
        status.Initialize();
        try
        {
            SetupSkill();
            AddMana(3, 2, 1);
            ClickUnit();
            m_skillButton.onClick.Invoke();
            ClickUnit();
            status.ApplyStatusEffect(m_unit, StatusTypes.Cooldown, 1, m_skill);
            m_rightButton.onClick.Invoke();
            Assert.That(m_skill.Executions, Is.Zero);
            Assert.That(PlayerTeamManager.Instance.GetResources(), Is.EqualTo(Tuple.Create(3, 2, 1)));
            Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.False);
            Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
        }
        finally
        {
            Object.DestroyImmediate(statusObject);
        }
    }

    [Test]
    public void CancelingAffordableSkillDoesNotSpendManaOrExecute()
    {
        SetupSkill();
        AddMana(3, 2, 1);
        ClickUnit();
        m_skillButton.onClick.Invoke();
        ClickUnit();
        m_leftButton.onClick.Invoke();
        Assert.That(PlayerTeamManager.Instance.GetResources(), Is.EqualTo(Tuple.Create(3, 2, 1)));
        Assert.That(m_skill.Executions, Is.Zero);
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
    }

    [Test]
    public void ManaLostBeforeConfirmationPreventsSpendingAndActivation()
    {
        SetupSkill();
        AddMana(2, 1, 0);
        ClickUnit();
        m_skillButton.onClick.Invoke();
        ClickUnit();
        Assert.That(PlayerTeamManager.Instance.TrySpend(new Mana { m_red = 1 }), Is.True);
        LogAssert.Expect(LogType.Warning, "Not enough mana to use Test Skill.");
        m_rightButton.onClick.Invoke();
        Assert.That(PlayerTeamManager.Instance.GetResources(), Is.EqualTo(Tuple.Create(1, 1, 0)));
        Assert.That(m_skill.Executions, Is.Zero);
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
        Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("End Turn"));
    }

    [Test]
    public void ReplacingAndClearingRequestsDoesNotAccumulateListeners()
    {
        int firstCallbacks = 0;
        int secondCallbacks = 0;
        m_interaction.RequestTarget(Request(true, _ => firstCallbacks++));
        m_interaction.RequestTarget(Request(true, _ => secondCallbacks++));
        Assert.That(m_leftObject.activeSelf, Is.True);
        Assert.That(ListenerCount(EventNames.CancelClicked), Is.EqualTo(1));
        Assert.That(ListenerCount(EventNames.Confirm), Is.EqualTo(1));

        m_interaction.ClearTargetRequest();
        Assert.That(m_leftObject.activeSelf, Is.False);
        EventManager.TriggerEventImmediate(EventNames.Confirm);
        Assert.That(firstCallbacks, Is.Zero);
        Assert.That(secondCallbacks, Is.Zero);
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
    }

    [Test]
    public void HiddenButtonStillReceivesSetupAndLockDoesNotShowItOnRelease()
    {
        var token = new SideButtonInputLock();
        token.Acquire();
        EventManager.TriggerEventImmediate(EventNames.CancelBtnSetup);
        Assert.That(m_leftObject.activeSelf, Is.False);
        Assert.That(m_leftObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("Cancel"));
        CombatManager.SideButtons.SetVisibility(SideButton.Right, false);
        EventManager.TriggerEventImmediate(EventNames.ConfirmBtnSetup);
        Assert.That(m_rightObject.activeSelf, Is.False);
        Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("Confirm"));

        m_interaction.RequestTarget(Request(true, _ => { }));
        Assert.That(m_leftObject.activeSelf, Is.True);
        Assert.That(m_leftButton.interactable, Is.False);
        m_interaction.ClearTargetRequest();
        token.Release();
        Assert.That(m_leftObject.activeSelf, Is.False);
        Assert.That(m_leftButton.interactable, Is.True);
    }

    [Test]
    public void EndTurnWithSkillMenuOpenClosesItAndStartsNextTurnNormally()
    {
        var rollRequests = SetupTurns();
        SetupSkill();
        EventManager.TriggerEventImmediate(EventNames.EndTurnSetup);
        ClickUnit();
        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.True);
        Assert.That(m_leftObject.activeSelf, Is.True);

        m_rightButton.onClick.Invoke();

        AssertNextTurnStartedNormally(rollRequests);
    }

    [Test]
    public void EndTurnDuringTargetSelectionDiscardsRequestAndStartsNextTurnNormally()
    {
        var rollRequests = SetupTurns();
        SetupSkill();
        int callbacks = 0;
        m_interaction.RequestTarget(Request(false, _ => callbacks++));
        ClickUnit();
        Assert.That(SelectedTargets(), Is.Not.Empty);

        EventManager.TriggerEventImmediate(EventNames.EndTurn);

        Assert.That(SelectedTargets(), Is.Empty);
        Assert.That(((VisibilityTestUnitController)m_unit).Highlighted, Is.False);
        EventManager.TriggerEventImmediate(EventNames.Confirm);
        Assert.That(callbacks, Is.Zero);
        AssertNextTurnStartedNormally(rollRequests);
    }

    [Test]
    public void EndTurnDuringTargetSelectionRespectsSideButtonLock()
    {
        SetupTurns();
        m_interaction.RequestTarget(Request(false, _ => Assert.Fail("Discarded request completed.")));
        var token = new SideButtonInputLock();
        token.Acquire();

        EventManager.TriggerEventImmediate(EventNames.EndTurn);

        Assert.That(m_leftObject.activeSelf, Is.False);
        Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("End Turn"));
        Assert.That(m_rightButton.interactable, Is.False);
        token.Release();
        Assert.That(m_rightButton.interactable, Is.True);
    }

    private List<DiceRollRequest> SetupTurns()
    {
        Invoke(m_interactionObject.GetComponent<CombatManager>(), "Awake");
        m_character = ScriptableObject.CreateInstance<BaseCharacters>();
        m_die = ScriptableObject.CreateInstance<ResourceDice>();
        m_character.m_lstDiceValues.Add(m_die);
        typeof(UnitController).GetField("m_baseCharacter", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(m_unit, m_character);
        m_enemyUnitObject = new GameObject("Enemy");
        var enemy = m_enemyUnitObject.AddComponent<UnitController>();
        m_enemyTeamObject = new GameObject("EnemyTeam");
        var enemyTeam = m_enemyTeamObject.AddComponent<EnemyTeamManager>();
        typeof(EnemyTeamManager).GetProperty("Instance").SetValue(null, enemyTeam);
        typeof(TeamManager).GetField("m_Units", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(enemyTeam, new[] { enemy });
        Assert.That(m_interactionObject.GetComponent<CombatManager>().InitializeCombat(
            new[] { m_character }, new[] { (int)m_character.m_nHealth }, new[] { m_character }), Is.True);
        var rollRequests = new List<DiceRollRequest>();
        EventManager.Register(EventNames.EnableDiceLaunch,
            new GameUtility.EventHandler<DiceRollRequest>(rollRequests.Add));
        return rollRequests;
    }

    private void AssertNextTurnStartedNormally(List<DiceRollRequest> rollRequests)
    {
        Assert.That(rollRequests, Has.Count.EqualTo(1));
        Assert.That(m_interaction.InteractionMode, Is.EqualTo(InteractionMode.DEFAULT));
        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.False);
        Assert.That(m_leftObject.activeSelf, Is.False);
        Assert.That(m_rightObject.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("End Turn"));
        Assert.That(m_rightButton.interactable, Is.True);

        ClickUnit();
        Assert.That(m_menuObject.GetComponent<Canvas>().enabled, Is.True);
        Assert.That(m_leftObject.activeSelf, Is.True);
    }

    private List<UnitController> SelectedTargets()
    {
        return (List<UnitController>)typeof(UnitInteractionHandler)
            .GetField("m_lstSelectedTargets", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(m_interaction);
    }

    private void SetupSkill()
    {
        m_skill = ScriptableObject.CreateInstance<VisibilityTestSkill>();
        m_skill.name = "Test Skill";
        m_skill.m_maxTargetNumber = 1;
        m_skill.m_targetScope = TargetScope.ALLY;
        m_skill.m_targetType = TargetType.SINGLE;
        var skillButtonObject = CreateButton("Skill");
        skillButtonObject.transform.SetParent(m_menuObject.transform);
        m_skillButton = skillButtonObject.GetComponent<Button>();
        m_menu.m_SkillButton[0] = m_skillButton;
        typeof(UnitController).GetField("m_lstSkills", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(m_unit, new BaseSkill[] { m_skill });
    }

    private EnemyUnitController SetupEnemy()
    {
        m_enemyUnitObject = new GameObject("Enemy");
        var enemy = m_enemyUnitObject.AddComponent<EnemyUnitController>();
        enemy.m_objSkillMenuPosition = m_enemyUnitObject;
        typeof(UnitController).GetField("m_outline", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(enemy, m_enemyUnitObject.AddComponent<Outline>());
        typeof(UnitController).GetField("m_lstSkills", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(enemy, new BaseSkill[] { m_skill });
        m_enemyTeamObject = new GameObject("EnemyTeam");
        var team = m_enemyTeamObject.AddComponent<EnemyTeamManager>();
        typeof(EnemyTeamManager).GetProperty("Instance").SetValue(null, team);
        typeof(TeamManager).GetField("m_Units", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(team, new UnitController[] { enemy });
        return enemy;
    }

    private void ClickEnemy()
    {
        m_interaction.OnUnitClicked(new UnitClickedEventData { unitType = UnitType.ENEMY, unitId = 0 });
    }

    private static void AddMana(int red, int blue, int yellow)
    {
        PlayerTeamManager.UpdateResources(new Event_ResourceUpdate { red = red, blue = blue, yellow = yellow });
    }

    private void ClickUnit(int unitId = 0)
    {
        m_interaction.OnUnitClicked(new UnitClickedEventData { unitType = UnitType.PLAYER, unitId = unitId });
    }

    private static TargetRequestEventData Request(bool singleTarget, Action<List<UnitController>> callback)
    {
        return new TargetRequestEventData(singleTarget ? 1 : 2, singleTarget, TargetScope.ALLY, TargetType.SINGLE, callback);
    }

    private static int ListenerCount(string eventName)
    {
        var events = (Dictionary<string, List<EventHandlerBase>>)typeof(EventManager)
            .GetField("m_dEventDictionary", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(EventManager.Instance);
        return events[eventName].Count;
    }

    private static GameObject CreateButton(string name)
    {
        var button = new GameObject(name, typeof(RectTransform), typeof(Button));
        var label = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
        label.transform.SetParent(button.transform);
        label.AddComponent<TextMeshProUGUI>();
        return button;
    }

    private static void ResetOwner()
    {
        typeof(CombatManager).GetMethod("ResetSideButtons", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
    }

    private static void Invoke(object target, string name, params object[] arguments)
    {
        target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, arguments);
    }
}

public sealed class VisibilityTestUnitController : UnitController
{
    public bool Highlighted { get; private set; }

    public override void Highlight() => Highlighted = true;
    public override void Unhighlight() => Highlighted = false;
}

public sealed class VisibilityTestSkill : BaseSkill
{
    public int Executions { get; private set; }
    public UnitController LastCaster { get; private set; }
    public UnitController LastTarget { get; private set; }
    public override Mana ManaCost => new Mana { m_red = 2, m_blue = 1 };

    public override void Execute(UnitController caster, UnitController target, BaseSkill sourceSkill)
    {
        Executions++;
        LastCaster = caster;
        LastTarget = target;
    }
}
