using System.Reflection;
using GameUtility;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class UnitHudHandlerTests
{
    private GameObject m_unitObject;
    private GameObject m_barObject;
    private GameObject m_statusObject;
    private BaseCharacters m_character;
    private UnitController m_unit;
    private UnitHudHandler m_hud;

    [SetUp]
    public void SetUp()
    {
        m_unitObject = new GameObject("TestUnit");
        m_unit = m_unitObject.AddComponent<UnitController>();
        m_hud = m_unitObject.AddComponent<UnitHudHandler>();
        m_barObject = new GameObject("HealthBar");
        m_barObject.transform.localScale = new Vector3(0.25f, 1f, 1f);
        SetField(m_hud, typeof(UnitHudHandler), "m_healthBar", m_barObject.transform);
        SetField(m_unit, typeof(UnitController), "m_unitHudHandler", m_hud);
        m_character = ScriptableObject.CreateInstance<BaseCharacters>();
        m_character.m_nHealth = 10;
        SetField(m_unit, typeof(UnitController), "m_baseCharacter", m_character);
    }

    [TearDown]
    public void TearDown()
    {
        if (m_statusObject != null)
        {
            Object.DestroyImmediate(m_statusObject);
        }
        if (EventManager.Instance != null)
        {
            Object.DestroyImmediate(EventManager.Instance.gameObject);
        }
        Object.DestroyImmediate(m_unitObject);
        Object.DestroyImmediate(m_barObject);
        Object.DestroyImmediate(m_character);
    }

    [Test]
    public void AwakeInitializesFullHealthBar()
    {
        InitializeUnit();

        Assert.That(m_unit.Health, Is.EqualTo(10));
        Assert.That(m_barObject.transform.localScale, Is.EqualTo(Vector3.one));
    }

    [Test]
    public void DamageUpdatesPartialAndZeroHealth()
    {
        InitializeUnit();
        m_unit.TakeDamage(3);
        Assert.That(m_unit.Health, Is.EqualTo(7));
        Assert.That(m_barObject.transform.localScale.x, Is.EqualTo(0.7f).Within(0.0001f));

        m_unit.TakeDamage(20);
        Assert.That(m_unit.Health, Is.Zero);
        Assert.That(m_barObject.transform.localScale.x, Is.Zero);
    }

    [Test]
    public void StatusModifiedDamageUpdatesBarFromActualRemainingHealth()
    {
        InitializeUnit();
        m_statusObject = new GameObject("StatusManager");
        var statuses = m_statusObject.AddComponent<StatusManager>();
        statuses.Initialize();
        statuses.ApplyStatusEffect(m_unit, StatusTypes.CarrionArmor, 2);

        m_unit.TakeDamage(4);

        Assert.That(m_unit.Health, Is.EqualTo(7));
        Assert.That(m_barObject.transform.localScale.x, Is.EqualTo(0.7f).Within(0.0001f));
    }

    [Test]
    public void ArmorAbsorptionUpdatesHealthBarFromRemainingDamage()
    {
        InitializeUnit();
        m_statusObject = new GameObject("StatusManager");
        var statuses = m_statusObject.AddComponent<StatusManager>();
        statuses.Initialize();
        statuses.ApplyStatusEffect(m_unit, StatusTypes.Armor, 2);

        m_unit.TakeDamage(5);

        Assert.That(m_unit.Health, Is.EqualTo(7));
        Assert.That(statuses.GetStackCount(m_unit, StatusTypes.Armor), Is.Zero);
        Assert.That(m_barObject.transform.localScale.x, Is.EqualTo(0.7f).Within(0.0001f));
    }

    [Test]
    public void MissingCharacterUsesFallbackHealthWithoutDereferencingAsset()
    {
        SetField(m_unit, typeof(UnitController), "m_baseCharacter", null);
        LogAssert.Expect(LogType.Error, "Unit TestUnit has no Outline component assigned.");
        InvokeAwake();
        LogAssert.Expect(LogType.Error, "Unit TestUnit has no BaseCharacters asset assigned.");
        typeof(UnitController).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(m_unit, null);
        Assert.That(m_unit.Health, Is.EqualTo(1));
        Assert.That(m_barObject.transform.localScale.x, Is.EqualTo(1f));

        m_unit.TakeDamage(1);
        Assert.That(m_unit.Health, Is.Zero);
        Assert.That(m_barObject.transform.localScale.x, Is.Zero);
    }

    [Test]
    public void MissingHudIsReportedAtInitializationAndDamageStillApplies()
    {
        SetField(m_unit, typeof(UnitController), "m_unitHudHandler", null);
        LogAssert.Expect(LogType.Error, "Unit TestUnit has no Outline component assigned.");
        LogAssert.Expect(LogType.Warning, "Unit TestUnit has no UnitHudHandler assigned. \n Visual Health bar will not be updated.");
        InvokeAwake();
        LogAssert.Expect(LogType.Warning, "Unit TestUnit has no UnitHudHandler assigned. \n Visual Health bar will not be updated.");
        m_unit.TakeDamage(3);
        Assert.That(m_unit.Health, Is.EqualTo(7));
    }

    [Test]
    public void MissingHealthBarIsReportedWithoutThrowing()
    {
        SetField(m_hud, typeof(UnitHudHandler), "m_healthBar", null);
        LogAssert.Expect(LogType.Error, "Unit HUD TestUnit has no health bar assigned.");
        m_hud.UpdateHealthBar(5, 10);
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void InvalidMaximumHealthIsReportedAndProducesEmptyBar(int maximum)
    {
        LogAssert.Expect(LogType.Error, $"Unit HUD TestUnit requires a positive maximum health; received {maximum}.");
        m_hud.UpdateHealthBar(5, maximum);
        Assert.That(m_barObject.transform.localScale, Is.EqualTo(new Vector3(0f, 1f, 1f)));
    }

    [Test]
    public void ZeroStartingHealthProducesEmptyBarAndReportsInvalidMaximum()
    {
        m_character.m_nHealth = 0;
        LogAssert.Expect(LogType.Error, "Unit TestUnit has no Outline component assigned.");
        LogAssert.Expect(LogType.Error, "Unit HUD TestUnit requires a positive maximum health; received 0.");
        InvokeAwake();
        Assert.That(m_unit.Health, Is.Zero);
        Assert.That(m_barObject.transform.localScale.x, Is.Zero);
    }

    [TestCase(-5, 0f)]
    [TestCase(15, 1f)]
    public void OutOfRangeHealthIsClamped(int health, float expected)
    {
        m_hud.UpdateHealthBar(health, 10);
        Assert.That(m_barObject.transform.localScale.x, Is.EqualTo(expected));
    }

    private void InitializeUnit()
    {
        LogAssert.Expect(LogType.Error, "Unit TestUnit has no Outline component assigned.");
        InvokeAwake();
    }

    private void InvokeAwake()
    {
        typeof(UnitController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(m_unit, null);
    }

    private static void SetField(object target, System.Type type, string name, object value)
    {
        type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
