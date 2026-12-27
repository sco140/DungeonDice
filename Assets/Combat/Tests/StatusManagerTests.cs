using System.Collections.Generic;
using System.Reflection;
using GameUtility;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class StatusManagerTests
{
    GameObject m_eventManagerObject;
    GameObject m_statusManagerObject;
    readonly List<GameObject> m_objects = new();
    StatusManager m_statusManager;

    [SetUp]
    public void SetUp()
    {
        m_eventManagerObject = new GameObject("EventManager");
        m_eventManagerObject.AddComponent<EventManager>();
        m_statusManagerObject = new GameObject("StatusManager");
        m_statusManager = m_statusManagerObject.AddComponent<StatusManager>();
        m_statusManager.Initialize();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var obj in m_objects)
        {
            Object.DestroyImmediate(obj);
        }
        m_objects.Clear();

        Object.DestroyImmediate(m_statusManagerObject);
        Object.DestroyImmediate(m_eventManagerObject);
    }

    [Test]
    public void InitializeEstablishesSingleton()
    {
        Assert.That(StatusManager.Instance, Is.SameAs(m_statusManager));
    }

    [Test]
    public void RepeatedInitializePreservesSingletonAndExistingEffects()
    {
        var unit = CreateUnit("Unit");
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Armor, 2);

        m_statusManager.Initialize();
        m_statusManager.Initialize();

        Assert.That(StatusManager.Instance, Is.SameAs(m_statusManager));
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Armor), Is.EqualTo(2));
    }

    [Test]
    public void DuplicateInitializationDestroysOnlyDuplicateComponent()
    {
        var duplicateObject = new GameObject("DuplicateStatusManager");
        m_objects.Add(duplicateObject);
        var duplicate = duplicateObject.AddComponent<StatusManager>();
        var otherComponent = duplicateObject.AddComponent<BoxCollider>();

        LogAssert.Expect(LogType.Error, "A second StatusManager cannot own combat statuses.");
        duplicate.Initialize();

        Assert.That(duplicate == null, Is.True);
        Assert.That(duplicateObject == null, Is.False);
        Assert.That(otherComponent == null, Is.False);
        Assert.That(StatusManager.Instance, Is.SameAs(m_statusManager));
    }

    [Test]
    public void DestroyingOwnerClearsSingletonAndAllowsReplacement()
    {
        Object.DestroyImmediate(m_statusManagerObject);
        Assert.That(StatusManager.Instance, Is.Null);

        m_statusManagerObject = new GameObject("ReplacementStatusManager");
        m_statusManager = m_statusManagerObject.AddComponent<StatusManager>();
        m_statusManager.Initialize();
        Assert.That(StatusManager.Instance, Is.SameAs(m_statusManager));
    }

    [Test]
    public void DestroyingUninitializedManagerDoesNotClearSingleton()
    {
        var otherObject = new GameObject("OtherStatusManager");
        otherObject.AddComponent<StatusManager>();
        Object.DestroyImmediate(otherObject);

        Assert.That(StatusManager.Instance, Is.SameAs(m_statusManager));
    }

    [Test]
    public void AppliesAndStacksEveryRequestedStatus()
    {
        var unit = CreateUnit("Unit");
        var skill = ScriptableObject.CreateInstance<Activate>();

        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Armor, 1);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Burn, 1);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Bleeding, 1);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.CarrionArmor, 1);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Cooldown, 1, skill);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Usage_Cooldown, 2, skill, 3);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Dodge, 1, skill);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Dodge, 1, skill);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Freeze, 1);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Poison, 1);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Stun, 1);

        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Armor), Is.EqualTo(1));
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Bleeding), Is.EqualTo(1));
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Dodge), Is.EqualTo(1));
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Usage_Cooldown), Is.EqualTo(2));
    }

    [Test]
    public void ArmorAbsorbsDamageForItsOwnerAndUnsubscribesWhenDepleted()
    {
        var owner = CreateUnit("ArmorOwner", 20);
        var other = CreateUnit("OtherUnit", 20);
        m_statusManager.ApplyStatusEffect(owner, StatusTypes.Armor, 5);

        other.TakeDamage(2);
        Assert.That(other.Health, Is.EqualTo(18));
        Assert.That(m_statusManager.GetStackCount(owner, StatusTypes.Armor), Is.EqualTo(5));
        owner.TakeDamage(3);
        Assert.That(owner.Health, Is.EqualTo(20));
        Assert.That(m_statusManager.GetStackCount(owner, StatusTypes.Armor), Is.EqualTo(2));
        owner.TakeDamage(4);
        Assert.That(owner.Health, Is.EqualTo(18));
        Assert.That(m_statusManager.GetStackCount(owner, StatusTypes.Armor), Is.Zero);
        owner.TakeDamage(1);
        Assert.That(owner.Health, Is.EqualTo(17));

        var events = (Dictionary<string, List<EventHandlerBase>>)typeof(EventManager)
            .GetField("m_dEventDictionary", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(EventManager.Instance);
        Assert.That(events[EventNames.BeforeDamageTaken], Is.Empty);
    }

    [Test]
    public void ArmorExactAbsorptionExpiresAndDoesNotAffectFutureDamage()
    {
        var unit = CreateUnit("ExactArmor", 10);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Armor, 2);
        unit.TakeDamage(2);
        Assert.That(unit.Health, Is.EqualTo(10));
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Armor), Is.Zero);
        unit.TakeDamage(3);
        Assert.That(unit.Health, Is.EqualTo(7));
    }

    [TestCase(DamageType.Burn)]
    [TestCase(DamageType.Bleeding)]
    [TestCase(DamageType.Poison)]
    public void ArmorOnlyAbsorbsNormalDamageToItsOwner(DamageType damageType)
    {
        var owner = CreateUnit("ArmorOwner", 20);
        var other = CreateUnit("OtherUnit", 20);
        m_statusManager.ApplyStatusEffect(owner, StatusTypes.Armor, 5);

        owner.TakeDamage(3, damageType, other);
        Assert.That(owner.Health, Is.EqualTo(17));
        Assert.That(m_statusManager.GetStackCount(owner, StatusTypes.Armor), Is.EqualTo(5));

        other.TakeDamage(2, DamageType.Normal, owner);
        Assert.That(other.Health, Is.EqualTo(18));
        Assert.That(m_statusManager.GetStackCount(owner, StatusTypes.Armor), Is.EqualTo(5));

        owner.TakeDamage(2, DamageType.Normal, other);
        Assert.That(owner.Health, Is.EqualTo(17));
        Assert.That(m_statusManager.GetStackCount(owner, StatusTypes.Armor), Is.EqualTo(3));

        owner.TakeDamage(4, DamageType.Normal, other);
        Assert.That(owner.Health, Is.EqualTo(16));
        Assert.That(m_statusManager.GetStackCount(owner, StatusTypes.Armor), Is.Zero);
    }

    [TestCase(1, 0)]
    [TestCase(2, 1)]
    [TestCase(4, 2)]
    [TestCase(5, 3)]
    public void PoisonDealsDamageAndDecaysAtTurnEnd(int initialStacks, int remainingStacks)
    {
        var unit = CreateUnit("Poisoned", 30);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Poison, initialStacks);
        EventManager.TriggerEventImmediate(EventNames.BeforeTurnEnd, new TurnEventMessage(unit));
        Assert.That(unit.Health, Is.EqualTo(30 - initialStacks));
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Poison), Is.EqualTo(remainingStacks));
        if (initialStacks == 1)
        {
            EventManager.TriggerEventImmediate(EventNames.BeforeTurnEnd, new TurnEventMessage(unit));
            Assert.That(unit.Health, Is.EqualTo(29));
            Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Poison), Is.Zero);
        }
    }

    [Test]
    public void BleedingTriggersAtTurnStartAndRemovesStacks()
    {
        var unit = CreateUnit("BleedingUnit", 10);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Bleeding, 2);

        EventManager.TriggerEventImmediate(
            EventNames.BeforeTurnStart,
            new TurnEventMessage(unit));

        Assert.That(unit.Health, Is.EqualTo(8));
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Bleeding), Is.Zero);
    }

    [Test]
    public void CooldownOnlyBlocksItsAssociatedSkill()
    {
        var unit = CreateUnit("CooldownUnit");
        var affectedSkill = ScriptableObject.CreateInstance<Activate>();
        var otherSkill = ScriptableObject.CreateInstance<Activate>();
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Cooldown, 1, affectedSkill);

        Assert.That(m_statusManager.CanActivateSkill(unit, affectedSkill), Is.False);
        Assert.That(m_statusManager.CanActivateSkill(unit, otherSkill), Is.True);

        EventManager.TriggerEventImmediate(
            EventNames.BeforeTurnStart,
            new TurnEventMessage(unit));
        Assert.That(m_statusManager.CanActivateSkill(unit, affectedSkill), Is.True);
    }

    [Test]
    public void UsageCooldownAppliesCooldownAfterRequiredSuccessfulActivations()
    {
        var unit = CreateUnit("UsageUnit");
        var skill = ScriptableObject.CreateInstance<Activate>();
        m_statusManager.ApplyStatusEffect(
            unit, StatusTypes.Usage_Cooldown, 2, skill, 3);

        var firstActivation = new SkillActivationEventMessage(
            unit, skill, new List<UnitController> { unit });
        EventManager.TriggerEventImmediate(
            EventNames.AfterSkillActivate, firstActivation);
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Usage_Cooldown), Is.EqualTo(2));

        var secondActivation = new SkillActivationEventMessage(
            unit, skill, new List<UnitController> { unit });
        EventManager.TriggerEventImmediate(
            EventNames.AfterSkillActivate, secondActivation);
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Usage_Cooldown), Is.Zero);
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Cooldown), Is.EqualTo(3));
    }

    [Test]
    public void DodgeCancelsOnlyAbilitiesTargetingItsHolder()
    {
        var holder = CreateUnit("DodgeHolder");
        var other = CreateUnit("Other");
        var skill = ScriptableObject.CreateInstance<Activate>();
        m_statusManager.ApplyStatusEffect(holder, StatusTypes.Dodge, 1);

        var otherActivation = new SkillActivationEventMessage(
            holder, skill, new List<UnitController> { other });
        EventManager.TriggerEventImmediate(
            EventNames.BeforeSkillActivate, otherActivation);
        Assert.That(otherActivation.Cancelled, Is.False);
        Assert.That(m_statusManager.GetStackCount(holder, StatusTypes.Dodge), Is.EqualTo(1));

        var holderActivation = new SkillActivationEventMessage(
            holder, skill, new List<UnitController> { holder });
        EventManager.TriggerEventImmediate(
            EventNames.BeforeSkillActivate, holderActivation);
        Assert.That(holderActivation.Cancelled, Is.True);
        Assert.That(m_statusManager.GetStackCount(holder, StatusTypes.Dodge), Is.Zero);
    }

    [Test]
    public void CarrionArmorTriggersGlobalBleedingAndThenExpires()
    {
        var armorHolder = CreateUnit("ArmorHolder", 10);
        var bleedingHolder = CreateUnit("BleedingHolder", 10);
        m_statusManager.ApplyStatusEffect(bleedingHolder, StatusTypes.Bleeding, 2);
        m_statusManager.ApplyStatusEffect(armorHolder, StatusTypes.CarrionArmor, 2);

        armorHolder.TakeDamage(4);

        Assert.That(armorHolder.Health, Is.EqualTo(3));
        Assert.That(bleedingHolder.Health, Is.EqualTo(8));
        Assert.That(m_statusManager.AnyUnitHasStatus(StatusTypes.Bleeding), Is.False);
        Assert.That(m_statusManager.GetStackCount(armorHolder, StatusTypes.CarrionArmor), Is.Zero);
    }

    [Test]
    public void FreezeUsesTotalSkillCostAndPoisonDecaysAtTurnEnd()
    {
        var unit = CreateUnit("FrozenPoisonedUnit", 10);
        var skill = ScriptableObject.CreateInstance<Activate>();
        skill.m_manaCost.m_red = 1;
        skill.m_manaCost.m_blue = 1;
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Freeze, 3);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Poison, 4);

        Assert.That(m_statusManager.CanActivateSkill(unit, skill), Is.False);
        skill.m_manaCost.m_blue = 2;
        Assert.That(m_statusManager.CanActivateSkill(unit, skill), Is.True);

        EventManager.TriggerEventImmediate(
            EventNames.BeforeTurnEnd,
            new TurnEventMessage(unit));
        Assert.That(unit.Health, Is.EqualTo(6));
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Poison), Is.EqualTo(2));
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Freeze), Is.Zero);
    }

    [Test]
    public void StunCancelsResourceGainOnlyForItsHolder()
    {
        var stunned = CreateUnit("StunnedUnit");
        var other = CreateUnit("OtherUnit");
        m_statusManager.ApplyStatusEffect(stunned, StatusTypes.Stun, 1);

        var stunnedGain = new Event_ResourceUpdate { source = stunned, red = 2 };
        EventManager.TriggerEventImmediate(EventNames.BeforeResourceGain, stunnedGain);
        Assert.That(stunnedGain.Cancelled, Is.True);
        Assert.That(stunnedGain.red, Is.Zero);

        var otherGain = new Event_ResourceUpdate { source = other, red = 2 };
        EventManager.TriggerEventImmediate(EventNames.BeforeResourceGain, otherGain);
        Assert.That(otherGain.Cancelled, Is.False);
        Assert.That(otherGain.red, Is.EqualTo(2));
    }

    [Test]
    public void DefeatedUnitsDoNotReceivePeriodicBleedingDamage()
    {
        var unit = CreateUnit("DefeatedUnit", 0);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Bleeding, 2);

        EventManager.TriggerEventImmediate(
            EventNames.BeforeTurnStart,
            new TurnEventMessage(unit));

        Assert.That(unit.Health, Is.Zero);
    }

    [Test]
    public void RemovedHandlersDoNotTriggerLater()
    {
        var unit = CreateUnit("RemovedStatusUnit", 10);
        m_statusManager.ApplyStatusEffect(unit, StatusTypes.Poison, 2);
        Assert.That(m_statusManager.RemoveStack(unit, StatusTypes.Poison), Is.True);
        Assert.That(m_statusManager.GetStackCount(unit, StatusTypes.Poison), Is.EqualTo(1));
        Assert.That(m_statusManager.RemoveStack(unit, StatusTypes.Poison), Is.True);

        EventManager.TriggerEventImmediate(
            EventNames.BeforeTurnEnd,
            new TurnEventMessage(unit));

        Assert.That(unit.Health, Is.EqualTo(10));
    }

    UnitController CreateUnit(string name, int health = 1)
    {
        var obj = new GameObject(name);
        m_objects.Add(obj);
        var unit = obj.AddComponent<UnitController>();
        var field = typeof(UnitController).GetField(
            "m_health", BindingFlags.Instance | BindingFlags.NonPublic);
        field.SetValue(unit, health);
        return unit;
    }
}
