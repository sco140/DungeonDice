#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using GameUtility;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class DiceReuseTests
{
    private readonly List<Object> m_owned = new();
    private Vector3 m_originalGravity;
    private int m_originalSolverIterations;
    private int m_originalSolverVelocityIterations;

    [SetUp]
    public void SetUp()
    {
        m_originalGravity = Physics.gravity;
        m_originalSolverIterations = Physics.defaultSolverIterations;
        m_originalSolverVelocityIterations = Physics.defaultSolverVelocityIterations;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        for (int i = m_owned.Count - 1; i >= 0; i--)
        {
            if (m_owned[i] != null) Object.Destroy(m_owned[i]);
        }
        m_owned.Clear();
        yield return null;
        Physics.gravity = m_originalGravity;
        Physics.defaultSolverIterations = m_originalSolverIterations;
        Physics.defaultSolverVelocityIterations = m_originalSolverVelocityIterations;
        typeof(PlayerTeamManager).GetProperty("Instance").SetValue(null, null);
        typeof(SkillMenuHandler).GetField("m_Instance", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
        typeof(CombatManager).GetMethod("ResetSideButtons", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
    }

    [UnityTest]
    public IEnumerator EndTurnReusesSettledDiceAtTheirSpawnPositions()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Dice/D6.prefab");
        Assert.That(prefab, Is.Not.Null);
        var gameObject = Track(new GameObject("TestCombatManager"));
        gameObject.AddComponent<CombatManager>();
        var spawn = Track(new GameObject("TestSpawn"));
        spawn.transform.position = new Vector3(20, 15, 5);
        var managerObject = Track(new GameObject("TestDiceManager"));
        managerObject.SetActive(false);
        var diceManager = managerObject.AddComponent<DiceManager>();
        SetField(diceManager, "diePrefab", prefab);
        SetField(diceManager, "diceSpawnPoint", spawn);
        diceManager.m_spawnPadding = 3;
        managerObject.SetActive(true);

        var character = Track(ScriptableObject.CreateInstance<BaseCharacters>());
        var dice = Track(ScriptableObject.CreateInstance<ResourceDice>());
        character.m_lstDiceValues = new List<BaseDice> { dice, dice };
        var unitObject = Track(new GameObject("TestUnit"));
        unitObject.SetActive(false);
        var unit = unitObject.AddComponent<UnitController>();
        var outline = unitObject.AddComponent<Outline>();
        SetField(unit, "m_baseCharacter", character, typeof(UnitController));
        SetField(unit, "m_outline", outline, typeof(UnitController));
        unitObject.SetActive(true);
        var teamObject = Track(new GameObject("TestTeam"));
        teamObject.SetActive(false);
        var team = teamObject.AddComponent<PlayerTeamManager>();
        SetField(team, "m_Units", new UnitController[] { unit }, typeof(TeamManager));
        teamObject.SetActive(true);

        var enemyObject = Track(new GameObject("TestEnemy"));
        enemyObject.SetActive(false);
        var enemyUnit = enemyObject.AddComponent<UnitController>();
        SetField(enemyUnit, "m_baseCharacter", character, typeof(UnitController));
        SetField(enemyUnit, "m_outline", enemyObject.AddComponent<Outline>(), typeof(UnitController));
        enemyObject.SetActive(true);
        var enemyTeamObject = Track(new GameObject("TestEnemyTeam"));
        enemyTeamObject.SetActive(false);
        var enemyTeam = enemyTeamObject.AddComponent<EnemyTeamManager>();
        SetField(enemyTeam, "m_Units", new UnitController[] { enemyUnit }, typeof(TeamManager));
        enemyTeamObject.SetActive(true);

        var panel = Track(new GameObject("TestDicePanel"));
        var rollerObject = Track(new GameObject("TestDiceRoller", typeof(RectTransform), typeof(Image)));
        rollerObject.SetActive(false);
        var roller = rollerObject.AddComponent<DiceRollerController>();
        roller.m_objDiceCameraPanel = panel;
        roller.m_cBackgroundPanel = rollerObject.GetComponent<Image>();
        rollerObject.SetActive(true);
        Track(new GameObject("TestSkillMenu", typeof(Canvas), typeof(SkillMenuHandler)));
        var buttonObject = Track(new GameObject("TestSideButton", typeof(RectTransform), typeof(Button)));
        var button = buttonObject.GetComponent<Button>();
        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
        labelObject.transform.SetParent(buttonObject.transform);
        labelObject.AddComponent<TextMeshProUGUI>();
        buttonObject.AddComponent<RightSideButtonHandler>();
        int completed = 0;
        var completedListener = new GameUtility.EventHandler(() => completed++);
        EventManager.Register(EventNames.AfterDiceRoll, completedListener);
        EventManager.Register(EventNames.BeforeDiceRoll, new GameUtility.EventHandler(() => { }));
        EventManager.Register(EventNames.AfterResourceDiceRoll, new GameUtility.EventHandler(() => { }));
        yield return null;

        var spawned = (List<GameObject>)typeof(DiceManager).GetField("m_spawnedDiceList", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(diceManager);
        Assert.That(spawned.Count, Is.EqualTo(2));
        var first = spawned[0];
        var second = spawned[1];
        Assert.That(button.interactable, Is.False);
        DiceManager.LaunchDice(Vector3.forward * 10);
        yield return new WaitForFixedUpdate();
        for (int i = 0; i < spawned.Count; i++)
        {
            var body = spawned[i].GetComponent<Rigidbody>();
            body.position = new Vector3(30 + i * 4, 1, 25);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();
        }
        for (int i = 0; i < 10 && completed == 0; i++)
        {
            yield return new WaitForFixedUpdate();
        }
        Assert.That(completed, Is.EqualTo(1), "First roll must complete before End Turn.");
        Assert.That(button.interactable, Is.True);
        var resources = team.GetResources();
        Assert.That(resources.Item1 + resources.Item2 + resources.Item3, Is.EqualTo(2));
        foreach (var die in spawned)
        {
            die.GetComponent<Rigidbody>().Sleep();
        }
        typeof(DiceManager).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(diceManager, null);
        foreach (var die in spawned)
        {
            var body = die.GetComponent<Rigidbody>();
            Assert.That(body.IsSleeping(), Is.True, "Completed dice must not receive idle torque.");
            body.linearVelocity = new Vector3(3, -2, 1);
        }
        Assert.That(labelObject.GetComponent<TextMeshProUGUI>().text, Is.EqualTo("End Turn"));
        button.onClick.Invoke();
        Assert.That(spawned[0], Is.SameAs(first));
        Assert.That(spawned[1], Is.SameAs(second));
        Assert.That(button.interactable, Is.False);
        for (int i = 0; i < spawned.Count; i++)
        {
            var body = spawned[i].GetComponent<Rigidbody>();
            var expected = spawn.transform.position + Vector3.right * (i == 0 ? -1.5f : 1.5f);
            Assert.That(Vector3.Distance(body.position, expected), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(body.transform.position, expected), Is.LessThan(0.01f));
            Assert.That(body.linearVelocity.magnitude, Is.LessThan(0.01f));
            Assert.That(body.angularVelocity.magnitude, Is.GreaterThan(0));
            Assert.That(body.useGravity, Is.False);
            Assert.That(body.IsSleeping(), Is.False);
            var handler = spawned[i].GetComponent<DiceHandler>();
            Assert.That(typeof(DiceHandler).GetField("m_owner", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(handler), Is.SameAs(unit));
            Assert.That(typeof(DiceHandler).GetField("m_diceFaceInfo", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(handler), Is.SameAs(dice));
        }
        yield return new WaitForFixedUpdate();
        yield return null;
        for (int i = 0; i < spawned.Count; i++)
        {
            var expected = spawn.transform.position + Vector3.right * (i == 0 ? -1.5f : 1.5f);
            Assert.That(Vector3.Distance(spawned[i].GetComponent<Rigidbody>().position, expected), Is.LessThan(0.1f));
            Assert.That(Vector3.Distance(spawned[i].transform.position, expected), Is.LessThan(0.1f));
        }
        DiceManager.LaunchDice(Vector3.forward * 10);
        yield return new WaitForFixedUpdate();
        foreach (var die in spawned)
        {
            var body = die.GetComponent<Rigidbody>();
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();
        }
        for (int i = 0; i < 10 && completed < 2; i++)
        {
            yield return new WaitForFixedUpdate();
        }
        Assert.That(completed, Is.EqualTo(2));
        Assert.That(button.interactable, Is.True);
        resources = team.GetResources();
        Assert.That(resources.Item1 + resources.Item2 + resources.Item3, Is.EqualTo(4));
    }

    private T Track<T>(T obj) where T : Object
    {
        m_owned.Add(obj);
        return obj;
    }

    private static void SetField(object target, string name, object value, System.Type declaringType = null)
    {
        (declaringType ?? target.GetType()).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
#endif
