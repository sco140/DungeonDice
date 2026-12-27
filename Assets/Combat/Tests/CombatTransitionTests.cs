using System.Collections.Generic;
using System.Reflection;
using DungeonDice;
using GameUtility;
using NUnit.Framework;
using TMPro;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class CombatTransitionTests
{
    private readonly List<Object> m_owned = new();
    private CombatManager m_combat;
    private PlayerTeamManager m_players;
    private EnemyTeamManager m_enemies;
    private UnitController m_player;
    private UnitController m_enemy;
    private BaseCharacters m_character;
    private CombatResultHandler m_result;

    [SetUp]
    public void SetUp()
    {
        m_character = Track(ScriptableObject.CreateInstance<BaseCharacters>());
        m_character.m_nHealth = 20;
        m_player = Track(new GameObject("Player")).AddComponent<UnitController>();
        m_enemy = Track(new GameObject("Enemy")).AddComponent<UnitController>();
        m_players = Track(new GameObject("Players")).AddComponent<PlayerTeamManager>();
        m_enemies = Track(new GameObject("Enemies")).AddComponent<EnemyTeamManager>();
        SetField(m_players, typeof(TeamManager), "m_Units", new[] { m_player });
        SetField(m_enemies, typeof(TeamManager), "m_Units", new[] { m_enemy });
        Invoke(m_players, "Awake");
        Invoke(m_enemies, "Awake");
        var resultObject = Track(new GameObject("Result", typeof(RectTransform)));
        m_result = resultObject.AddComponent<CombatResultHandler>();
        var win = new GameObject("Win", typeof(RectTransform), typeof(CanvasRenderer));
        win.transform.SetParent(resultObject.transform);
        m_result.m_winText = win.AddComponent<TextMeshProUGUI>();
        var lose = new GameObject("Lose", typeof(RectTransform), typeof(CanvasRenderer));
        lose.transform.SetParent(resultObject.transform);
        m_result.m_loseText = lose.AddComponent<TextMeshProUGUI>();
        var button = new GameObject("Continue", typeof(RectTransform), typeof(Button));
        button.transform.SetParent(resultObject.transform);
        UnityEventTools.AddPersistentListener(button.GetComponent<Button>().onClick, m_result.ConfirmResult);
        m_combat = Track(new GameObject("Combat")).AddComponent<CombatManager>();
        SetField(m_combat, typeof(CombatManager), "m_combatResultHandler", m_result);
        Invoke(m_combat, "Awake");
    }

    [TearDown]
    public void TearDown()
    {
        for (int i = m_owned.Count - 1; i >= 0; i--)
            if (m_owned[i] != null) Object.DestroyImmediate(m_owned[i]);
        m_owned.Clear();
        if (EventManager.Instance != null) Object.DestroyImmediate(EventManager.Instance.gameObject);
        typeof(CombatManager).GetMethod("ResetSideButtons", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
    }

    [Test]
    public void InitializationCopiesStateAndPreservesEncounterAndAssets()
    {
        var encounter = new object();
        var characters = new[] { m_character };
        var health = new[] { 7 };
        Assert.That(m_combat.InitializeCombat(characters, health, new[] { m_character }, encounter), Is.True);
        characters[0] = null;
        health[0] = 0;
        m_players.CopyTeamState(out var copiedCharacters, out var copiedHealth);
        Assert.That(copiedCharacters[0], Is.SameAs(m_character));
        Assert.That(copiedHealth[0], Is.EqualTo(7));
        Assert.That(m_enemy.Health, Is.EqualTo(20));
        Assert.That(m_character.m_nHealth, Is.EqualTo(20));
        Assert.That(m_combat.EncounterData, Is.SameAs(encounter));
        copiedHealth[0] = 1;
        Assert.That(m_player.Health, Is.EqualTo(7));
    }

    [Test]
    public void ConfiguredEnemyCharactersAreUsedWhenNotExplicitlySupplied()
    {
        SetField(m_enemies, typeof(EnemyTeamManager), "m_enemyCharacters", new[] { m_character });
        Assert.That(m_combat.InitializeCombat(new[] { m_character }, new[] { 10 }), Is.True);
        Assert.That(m_enemy.Character, Is.SameAs(m_character));
    }

    [Test]
    public void InvalidEnemyDoesNotPartiallyApplyPartyAndCanBeRetried()
    {
        LogAssert.Expect(LogType.Error, "Team Enemies has an invalid or duplicate unit, character, maximum health, or current health at slot 0.");
        Assert.That(m_combat.InitializeCombat(new[] { m_character }, new[] { 5 }), Is.False);
        Assert.That(m_player.Character, Is.Null);
        Assert.That(m_combat.InitializeCombat(new[] { m_character }, new[] { 5 }, new[] { m_character }), Is.True);
        Assert.That(m_player.Health, Is.EqualTo(5));
    }

    [TestCase(-1)]
    [TestCase(21)]
    public void RejectsOutOfRangeHealth(int health)
    {
        LogAssert.Expect(LogType.Error, "Team Players has an invalid or duplicate unit, character, maximum health, or current health at slot 0.");
        Assert.That(m_combat.InitializeCombat(new[] { m_character }, new[] { health }, new[] { m_character }), Is.False);
        Assert.That(m_player.Character, Is.Null);
    }

    [Test]
    public void EmptyTeamIsRejectedAndFailedInitializationDoesNotStartCombat()
    {
        SetField(m_enemies, typeof(TeamManager), "m_Units", new UnitController[0]);
        LogAssert.Expect(LogType.Error, "Team Enemies must have a nonempty unit array matching its character and health arrays.");
        Assert.That(m_combat.InitializeCombat(new[] { m_character }, new[] { 5 }), Is.False);
        Invoke(m_combat, "Start");
        Invoke(m_combat, "LateUpdate");
        Assert.That(m_player.Character, Is.Null);
    }

    [Test]
    public void EnemyWipeShowsVictoryAndReportsOnlyAfterConfirmation()
    {
        Assert.That(m_combat.InitializeCombat(new[] { m_character }, new[] { 1 }, new[] { m_character }), Is.True);
        var results = new List<bool>();
        m_combat.CombatCompleted += results.Add;
        Assert.That(m_result.gameObject.activeSelf, Is.False);
        m_result.GetComponentInChildren<Button>(true).onClick.Invoke();
        m_result.ConfirmResult();
        Assert.That(results, Is.Empty);
        m_enemy.TakeDamage(20);
        Assert.That(results, Is.Empty);
        Invoke(m_combat, "LateUpdate");
        Invoke(m_combat, "LateUpdate");
        Assert.That(results, Is.Empty);
        Assert.That(m_result.gameObject.activeSelf, Is.True);
        Assert.That(m_result.m_winText.gameObject.activeSelf, Is.True);
        Assert.That(m_result.m_loseText.gameObject.activeSelf, Is.False);
        m_player.TakeDamage(1);
        Invoke(m_combat, "LateUpdate");
        m_result.GetComponentInChildren<Button>().onClick.Invoke();
        m_result.ConfirmResult();
        Assert.That(results, Is.EqualTo(new[] { true }));
    }

    [Test]
    public void PlayerWipeShowsDefeatAndReportsOnlyOnce()
    {
        Assert.That(m_combat.InitializeCombat(new[] { m_character }, new[] { 1 }, new[] { m_character }), Is.True);
        var results = new List<bool>();
        m_combat.CombatCompleted += results.Add;
        m_player.TakeDamage(1);
        Invoke(m_combat, "LateUpdate");
        Assert.That(results, Is.Empty);
        Assert.That(m_result.gameObject.activeSelf, Is.True);
        Assert.That(m_result.m_winText.gameObject.activeSelf, Is.False);
        Assert.That(m_result.m_loseText.gameObject.activeSelf, Is.True);
        m_result.ConfirmResult();
        m_result.ConfirmResult();
        Assert.That(results, Is.EqualTo(new[] { false }));
    }

    [Test]
    public void UnwiredResultButtonIsReportedAndCanBeConfirmedAfterFixingIt()
    {
        var button = m_result.GetComponentInChildren<Button>(true);
        UnityEventTools.RemovePersistentListener(button.onClick, 0);
        Assert.That(m_combat.InitializeCombat(new[] { m_character }, new[] { 1 }, new[] { m_character }), Is.True);
        var results = new List<bool>();
        m_combat.CombatCompleted += results.Add;
        m_enemy.TakeDamage(20);
        LogAssert.Expect(LogType.Warning, "CombatResultScreen needs a button wired to CombatResultHandler.ConfirmResult.");
        Invoke(m_combat, "LateUpdate");
        Assert.That(m_result.gameObject.activeSelf, Is.True);
        Assert.That(results, Is.Empty);
        button.onClick.AddListener(m_result.ConfirmResult);
        button.onClick.Invoke();
        Assert.That(results, Is.EqualTo(new[] { true }));
    }

    [Test]
    public void MissingResultHandlerIsReportedWithoutCompletingCombat()
    {
        SetField(m_combat, typeof(CombatManager), "m_combatResultHandler", null);
        Assert.That(m_combat.InitializeCombat(new[] { m_character }, new[] { 1 }, new[] { m_character }), Is.True);
        int calls = 0;
        m_combat.CombatCompleted += _ => calls++;
        m_enemy.TakeDamage(20);
        LogAssert.Expect(LogType.Error, "CombatManager requires a separate CombatResultHandler screen to display the outcome.");
        Invoke(m_combat, "LateUpdate");
        Assert.That(calls, Is.Zero);
    }

    [Test]
    public void MissingResultTextIsReportedWithoutCompletingCombat()
    {
        m_result.m_winText = null;
        Assert.That(m_combat.InitializeCombat(new[] { m_character }, new[] { 1 }, new[] { m_character }), Is.True);
        int calls = 0;
        m_combat.CombatCompleted += _ => calls++;
        m_enemy.TakeDamage(20);
        LogAssert.Expect(LogType.Error, "CombatResultHandler requires distinct win and lose text children.");
        Invoke(m_combat, "LateUpdate");
        Assert.That(calls, Is.Zero);
        Assert.That(m_result.gameObject.activeSelf, Is.False);
    }

    [Test]
    public void SimultaneousWipeIsDeferredAndReportedOnceAsDefeat()
    {
        Assert.That(m_combat.InitializeCombat(new[] { m_character }, new[] { 1 }, new[] { m_character }), Is.True);
        int calls = 0;
        bool victory = true;
        m_combat.CombatCompleted += result => { calls++; victory = result; };
        System.Action<DamageEventMessage> retaliation = message =>
        {
            if (message.GetDamageTarget() == m_enemy) m_player.TakeDamage(1);
        };
        EventManager.Register(EventNames.AfterDamageTaken, new GameUtility.EventHandler<DamageEventMessage>(retaliation));
        m_enemy.TakeDamage(20);
        Assert.That(calls, Is.Zero);
        Invoke(m_combat, "LateUpdate");
        Invoke(m_combat, "LateUpdate");
        Assert.That(calls, Is.Zero);
        Assert.That(m_result.m_winText.gameObject.activeSelf, Is.False);
        Assert.That(m_result.m_loseText.gameObject.activeSelf, Is.True);
        m_result.ConfirmResult();
        m_result.ConfirmResult();
        Assert.That(calls, Is.EqualTo(1));
        Assert.That(victory, Is.False);
        EventManager.Unregister(EventNames.AfterDamageTaken, retaliation);
    }

    [Test]
    public void DestroyingStatusManagerUnsubscribesAllEffects()
    {
        var statusObject = Track(new GameObject("Statuses"));
        var statuses = statusObject.AddComponent<StatusManager>();
        statuses.Initialize();
        statuses.ApplyStatusEffect(m_player, StatusTypes.Armor, 2);
        statuses.ApplyStatusEffect(m_player, StatusTypes.Poison, 2);
        var events = (Dictionary<string, List<EventHandlerBase>>)typeof(EventManager)
            .GetField("m_dEventDictionary", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(EventManager.Instance);
        Assert.That(events[EventNames.BeforeDamageTaken], Has.Count.EqualTo(1));
        Assert.That(events[EventNames.BeforeTurnEnd], Has.Count.EqualTo(1));
        Invoke(statuses, "OnDestroy");
        Object.DestroyImmediate(statusObject);
        Assert.That(events[EventNames.BeforeDamageTaken], Is.Empty);
        Assert.That(events[EventNames.BeforeTurnEnd], Is.Empty);
        Assert.That(StatusManager.Instance, Is.Null);
    }

    private T Track<T>(T obj) where T : Object { m_owned.Add(obj); return obj; }
    private static void Invoke(object obj, string method) => obj.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(obj, null);
    private static void SetField(object obj, System.Type owner, string name, object value) => owner.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
}
