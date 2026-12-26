using System.Collections.Generic;
using System.Reflection;
using GameUtility;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SideButtonInteractabilityTests
{
    private GameObject m_leftObject;
    private GameObject m_rightObject;
    private Button m_left;
    private Button m_right;

    [SetUp]
    public void SetUp()
    {
        ResetOwner();
        m_leftObject = new GameObject("Left", typeof(RectTransform), typeof(Button));
        m_rightObject = new GameObject("Right", typeof(RectTransform), typeof(Button));
        m_left = m_leftObject.GetComponent<Button>();
        m_right = m_rightObject.GetComponent<Button>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(m_leftObject);
        Object.DestroyImmediate(m_rightObject);
        ResetOwner();
        if (EventManager.Instance != null)
        {
            Object.DestroyImmediate(EventManager.Instance.gameObject);
        }
    }

    [Test]
    public void EarlyLockAndOverlappingTokensApplyCurrentDesiredStates()
    {
        var first = new SideButtonInputLock();
        var second = new SideButtonInputLock();
        Assert.That(CombatManager.Instance, Is.Null);
        EventManager.TriggerEventImmediate(EventNames.AcquireSideButtonLock, first);
        EventManager.TriggerEventImmediate(EventNames.AcquireSideButtonLock, first);
        CombatManager.SideButtons.Attach(SideButton.Left, m_left);
        CombatManager.SideButtons.Attach(SideButton.Right, m_right);
        EventManager.TriggerEventImmediate(EventNames.AcquireSideButtonLock, second);
        CombatManager.SideButtons.SetDesired(SideButton.Left, true);
        CombatManager.SideButtons.SetDesired(SideButton.Right, false);
        EventManager.TriggerEventImmediate(EventNames.ReleaseSideButtonLock, first);
        EventManager.TriggerEventImmediate(EventNames.ReleaseSideButtonLock, first);
        Assert.That(m_left.interactable, Is.False);
        Assert.That(m_right.interactable, Is.False);

        EventManager.TriggerEventImmediate(EventNames.ReleaseSideButtonLock, second);
        Assert.That(m_left.interactable, Is.True);
        Assert.That(m_right.interactable, Is.False);
    }

    [Test]
    public void VisibilityRemainsIndependentFromLocksAndDesiredState()
    {
        CombatManager.SideButtons.Attach(SideButton.Left, m_left);
        CombatManager.SideButtons.Attach(SideButton.Right, m_right);
        Assert.That(m_leftObject.activeSelf, Is.False);
        Assert.That(m_rightObject.activeSelf, Is.True);

        var token = new SideButtonInputLock();
        token.Acquire();
        CombatManager.SideButtons.SetDesired(SideButton.Left, true);
        CombatManager.SideButtons.SetVisibility(SideButton.Left, true);
        CombatManager.SideButtons.SetVisibility(SideButton.Right, false);
        Assert.That(m_leftObject.activeSelf, Is.True);
        Assert.That(m_left.interactable, Is.False);
        Assert.That(m_rightObject.activeSelf, Is.False);

        CombatManager.SideButtons.SetVisibility(SideButton.Left, false);
        token.Release();
        Assert.That(m_leftObject.activeSelf, Is.False);
        Assert.That(m_left.interactable, Is.True);
        Assert.That(m_rightObject.activeSelf, Is.False);
    }

    [Test]
    public void VisibilitySetBeforeAttachmentIsAppliedToTheButton()
    {
        CombatManager.SideButtons.SetVisibility(SideButton.Left, true);
        CombatManager.SideButtons.SetVisibility(SideButton.Right, false);
        CombatManager.SideButtons.Attach(SideButton.Left, m_left);
        CombatManager.SideButtons.Attach(SideButton.Right, m_right);
        Assert.That(m_leftObject.activeSelf, Is.True);
        Assert.That(m_rightObject.activeSelf, Is.False);
    }

    [Test]
    public void ButtonReplacementKeepsLockAndOldDetachDoesNotDetachNewButton()
    {
        var token = new SideButtonInputLock();
        EventManager.TriggerEventImmediate(EventNames.AcquireSideButtonLock, token);
        var replacementObject = new GameObject("Replacement", typeof(RectTransform), typeof(Button));
        try
        {
            var replacement = replacementObject.GetComponent<Button>();
            CombatManager.SideButtons.Attach(SideButton.Left, m_left);
            CombatManager.SideButtons.Attach(SideButton.Left, replacement);
            CombatManager.DetachSideButton(SideButton.Left, m_left);
            CombatManager.SideButtons.Attach(SideButton.Left, replacement);
            Assert.That(replacement.interactable, Is.False);
            EventManager.TriggerEventImmediate(EventNames.ReleaseSideButtonLock, token);
            Assert.That(replacement.interactable, Is.True);
        }
        finally
        {
            Object.DestroyImmediate(replacementObject);
        }
    }

    [Test]
    public void EventManagerReplacementRetainsCombatManagerState()
    {
        var token = new SideButtonInputLock();
        CombatManager.SideButtons.Attach(SideButton.Left, m_left);
        EventManager.TriggerEventImmediate(EventNames.AcquireSideButtonLock, token);
        Object.DestroyImmediate(EventManager.Instance.gameObject);
        Assert.That(m_left.interactable, Is.False);
        token.Release();
        Assert.That(m_left.interactable, Is.True);
        Object.DestroyImmediate(EventManager.Instance.gameObject);
        token.Acquire();
        Assert.That(m_left.interactable, Is.False);
        token.Release();
        Assert.That(m_left.interactable, Is.True);
    }

    [Test]
    public void CombatManagerReplacementDoesNotLoseActiveLock()
    {
        var token = new SideButtonInputLock();
        token.Acquire();
        CombatManager.SideButtons.Attach(SideButton.Left, m_left);
        var firstObject = new GameObject("FirstCombatManager");
        var secondObject = new GameObject("SecondCombatManager");
        try
        {
            var first = firstObject.AddComponent<CombatManager>();
            InvokeAwake(first);
            typeof(CombatManager).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(first, null);
            var second = secondObject.AddComponent<CombatManager>();
            InvokeAwake(second);
            Assert.That(m_left.interactable, Is.False);
            token.Release();
            Assert.That(m_left.interactable, Is.True);
            typeof(CombatManager).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(second, null);
        }
        finally
        {
            Object.DestroyImmediate(firstObject);
            Object.DestroyImmediate(secondObject);
        }
    }

    [Test]
    public void HandlerSetupAndClickUseCombatManagerDesiredState()
    {
        var leftLabel = CreateLabel(m_leftObject);
        var rightLabel = CreateLabel(m_rightObject);
        var leftHandler = m_leftObject.AddComponent<LeftSideButtonHandler>();
        var rightHandler = m_rightObject.AddComponent<RightSideButtonHandler>();
        InvokeAwake(leftHandler);
        InvokeAwake(rightHandler);
        var token = new SideButtonInputLock();
        EventManager.TriggerEventImmediate(EventNames.AcquireSideButtonLock, token);
        EventManager.TriggerEventImmediate(EventNames.CancelBtnSetup);
        EventManager.TriggerEventImmediate(EventNames.ConfirmBtnSetup);
        Assert.That(leftLabel.text, Is.EqualTo("Cancel"));
        Assert.That(rightLabel.text, Is.EqualTo("Confirm"));
        Assert.That(m_left.interactable, Is.False);
        Assert.That(m_right.interactable, Is.False);
        rightHandler.SetButtonInteractable(false);
        EventManager.TriggerEventImmediate(EventNames.ReleaseSideButtonLock, token);
        Assert.That(m_left.interactable, Is.True);
        Assert.That(m_right.interactable, Is.False);

        EventManager.Register(EventNames.Confirm, new GameUtility.EventHandler(rightHandler.EndTurnSetup));
        rightHandler.ConfirmBtnSetup();
        m_right.onClick.Invoke();
        Assert.That(rightLabel.text, Is.EqualTo("End Turn"));
        Assert.That(m_right.interactable, Is.True);
    }

    [Test]
    public void DiceRollCompletionAndCleanupReleaseOnlyTheirOwnToken()
    {
        var managerObject = new GameObject("DiceManager");
        var prefab = new GameObject("Die", typeof(Rigidbody), typeof(DiceHandler));
        var spawnPoint = new GameObject("SpawnPoint");
        var unitObject = new GameObject("Unit");
        var die = ScriptableObject.CreateInstance<BurnDice>();
        var manager = managerObject.AddComponent<DiceManager>();
        typeof(DiceManager).GetProperty("Instance").SetValue(null, manager);
        typeof(DiceManager).GetField("diePrefab", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(manager, prefab);
        typeof(DiceManager).GetField("diceSpawnPoint", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(manager, spawnPoint);
        try
        {
            CombatManager.SideButtons.Attach(SideButton.Left, m_left);
            CombatManager.SideButtons.Attach(SideButton.Right, m_right);
            var owner = unitObject.AddComponent<UnitController>();
            var request = new DiceRollRequest(new List<DiceRollEntry> { new DiceRollEntry(die, owner) });
            var otherLock = new SideButtonInputLock();
            EventManager.TriggerEventImmediate(EventNames.AcquireSideButtonLock, otherLock);
            DiceManager.SetUpDice(request);
            DiceManager.SetUpDice(request);
            CombatManager.SideButtons.SetDesired(SideButton.Left, false);
            CombatManager.SideButtons.SetDesired(SideButton.Right, true);
            DiceManager.ProcessDiceValue("Die", owner, new BaseDice.DieFace<BurnDamage> { m_type = BurnDamage.Nothing });
            Assert.That(m_left.interactable, Is.False);
            Assert.That(m_right.interactable, Is.False);
            EventManager.TriggerEventImmediate(EventNames.ReleaseSideButtonLock, otherLock);
            Assert.That(m_left.interactable, Is.False);
            Assert.That(m_right.interactable, Is.True);

            var startNextRoll = new GameUtility.EventHandler(() => DiceManager.SetUpDice(request));
            EventManager.Register(EventNames.AfterDiceRoll, startNextRoll);
            DiceManager.SetUpDice(request);
            DiceManager.ProcessDiceValue("Die", owner, new BaseDice.DieFace<BurnDamage> { m_type = BurnDamage.Nothing });
            Assert.That(m_right.interactable, Is.False);
            EventManager.Unregister(EventNames.AfterDiceRoll, startNextRoll.GetDelegate());
            DiceManager.ProcessDiceValue("Die", owner, new BaseDice.DieFace<BurnDamage> { m_type = BurnDamage.Nothing });
            Assert.That(m_right.interactable, Is.True);

            EventManager.TriggerEventImmediate(EventNames.AcquireSideButtonLock, otherLock);
            DiceManager.SetUpDice(request);
            typeof(DiceManager).GetMethod("OnSceneUnloaded", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(manager, new object[] { spawnPoint.scene });
            Assert.That(m_right.interactable, Is.False);
            EventManager.TriggerEventImmediate(EventNames.ReleaseSideButtonLock, otherLock);
            Assert.That(m_right.interactable, Is.True);
        }
        finally
        {
            typeof(DiceManager).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(manager, null);
            Object.DestroyImmediate(managerObject);
            Object.DestroyImmediate(prefab);
            Object.DestroyImmediate(spawnPoint);
            Object.DestroyImmediate(unitObject);
            Object.DestroyImmediate(die);
        }
    }

    private static void ResetOwner()
    {
        typeof(CombatManager).GetMethod("ResetSideButtons", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
    }

    private static TextMeshProUGUI CreateLabel(GameObject parent)
    {
        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
        labelObject.transform.SetParent(parent.transform);
        return labelObject.AddComponent<TextMeshProUGUI>();
    }

    private static void InvokeAwake(MonoBehaviour component)
    {
        component.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(component, null);
    }
}
