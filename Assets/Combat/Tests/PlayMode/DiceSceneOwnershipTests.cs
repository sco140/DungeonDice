#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using GameUtility;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class DiceSceneOwnershipTests
{
    private Scene m_original;
    private Scene m_map;
    private Scene m_combat;
    private TraversalDice m_die;
    private Vector3 m_gravity;
    private int m_solverIterations;
    private int m_solverVelocityIterations;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        m_original = SceneManager.GetActiveScene();
        m_gravity = Physics.gravity;
        m_solverIterations = Physics.defaultSolverIterations;
        m_solverVelocityIterations = Physics.defaultSolverVelocityIterations;
        m_map = SceneManager.CreateScene("DiceOwnershipMap");
        m_combat = SceneManager.CreateScene("DiceOwnershipCombat");
        SceneManager.SetActiveScene(m_map);
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        DiceManager.DeactivateScene(m_map);
        DiceManager.DeactivateScene(m_combat);
        if (m_original.IsValid() && m_original.isLoaded) SceneManager.SetActiveScene(m_original);
        if (m_map.IsValid() && m_map.isLoaded) yield return SceneManager.UnloadSceneAsync(m_map);
        if (m_combat.IsValid() && m_combat.isLoaded) yield return SceneManager.UnloadSceneAsync(m_combat);
        if (m_die != null) Object.Destroy(m_die);
        Physics.gravity = m_gravity;
        Physics.defaultSolverIterations = m_solverIterations;
        Physics.defaultSolverVelocityIterations = m_solverVelocityIterations;
    }

    [UnityTest]
    public IEnumerator AdditiveOwnershipCanBeSuspendedSwitchedAndRestored()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Dice/D6.prefab");
        Assert.That(prefab, Is.Not.Null);
        var map = CreateManager(m_map, prefab, "Map", out var mapSpawn);
        var duplicate = CreateManager(m_map, prefab, "Duplicate", out _);
        var combat = CreateManager(m_combat, prefab, "Combat", out var combatSpawn);
        Assert.That(DiceManager.Instance, Is.SameAs(map));
        Assert.That(duplicate.GetComponent<BoxCollider>(), Is.Not.Null);
        Assert.That(combat.GetComponent<BoxCollider>(), Is.Not.Null);

        m_die = ScriptableObject.CreateInstance<TraversalDice>();
        var request = new DiceRollRequest(new List<DiceRollEntry> { new DiceRollEntry(m_die, null) });
        DiceManager.SetUpDice(request);
        var mapPool = Pool(map);
        Assert.That(mapPool.Count, Is.EqualTo(1));
        Assert.That(mapPool[0].transform.parent, Is.SameAs(mapSpawn.transform));
        DiceManager.LaunchDice(Vector3.forward * 10);

        map.gameObject.SetActive(false);
        Assert.That(DiceManager.Instance, Is.Null);
        Assert.That(mapPool, Is.Empty);
        Assert.That(DiceManager.ActivateScene(m_combat), Is.True);
        Assert.That(DiceManager.Instance, Is.SameAs(combat));
        Assert.That(DiceManager.ActivateScene(m_combat), Is.True);
        var version = typeof(DiceManager).GetField("m_rollVersion", BindingFlags.Instance | BindingFlags.NonPublic);
        var previousVersion = (int)version.GetValue(combat);
        GameUtility.EventManager.TriggerEventImmediate(GameUtility.EventNames.SetUpDice, request);
        Assert.That((int)version.GetValue(combat), Is.EqualTo(previousVersion + 1));
        var combatPool = Pool(combat);
        Assert.That(combatPool.Count, Is.EqualTo(1));
        Assert.That(combatPool[0].transform.parent, Is.SameAs(combatSpawn.transform));
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.That(DiceManager.Instance, Is.SameAs(combat));
        Assert.That(combatPool.Count, Is.EqualTo(1));
        Assert.That(typeof(DiceManager).GetField("m_rollLock", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(combat), Is.Not.Null,
            "A cancelled map die must not complete the combat roll.");

        Object.Destroy(combatPool[0]);
        yield return null;
        DiceManager.SetUpDice(request);
        Assert.That(combatPool.Count, Is.EqualTo(1));
        Assert.That(combatPool[0], Is.Not.Null);
        DiceManager.DeactivateScene(m_combat);
        DiceManager.DeactivateScene(m_combat);
        Assert.That(DiceManager.Instance, Is.Null);
        map.gameObject.SetActive(true);
        Assert.That(DiceManager.Instance, Is.SameAs(duplicate));
        duplicate.gameObject.SetActive(false);
        Assert.That(DiceManager.ActivateScene(m_map), Is.True);
        Assert.That(DiceManager.Instance, Is.SameAs(map));
        DiceManager.SetUpDice(request);
        Assert.That(mapPool.Count, Is.EqualTo(1));
        Assert.That(mapPool[0].transform.parent, Is.SameAs(mapSpawn.transform));
        Assert.That(DiceManager.ActivateScene(default), Is.False);
        Assert.That(DiceManager.Instance, Is.SameAs(map));
        Assert.That(SceneManager.SetActiveScene(m_combat), Is.True);
        Assert.That(DiceManager.Instance, Is.SameAs(combat));
        Assert.That(mapPool, Is.Empty);
        Assert.That(SceneManager.SetActiveScene(m_map), Is.True);
        Assert.That(DiceManager.Instance, Is.SameAs(map));
        yield return null;
    }

    private static DiceManager CreateManager(Scene scene, GameObject prefab, string name, out GameObject spawn)
    {
        spawn = new GameObject(name + "Spawn");
        SceneManager.MoveGameObjectToScene(spawn, scene);
        var obj = new GameObject(name + "DiceManager");
        obj.SetActive(false);
        SceneManager.MoveGameObjectToScene(obj, scene);
        obj.AddComponent<BoxCollider>();
        var manager = obj.AddComponent<DiceManager>();
        typeof(DiceManager).GetField("diePrefab", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(manager, prefab);
        typeof(DiceManager).GetField("diceSpawnPoint", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(manager, spawn);
        obj.SetActive(true);
        return manager;
    }

    private static List<GameObject> Pool(DiceManager manager)
    {
        return (List<GameObject>)typeof(DiceManager).GetField("m_spawnedDiceList", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
    }
}
#endif
