using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using GameUtility;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class CombatSceneLifecycleTests
{
    [UnityTest]
    public IEnumerator DirectCombatSceneStartsWithItsOwnTeamsAndDice()
    {
        var previous = SceneManager.GetActiveScene();
        var events = new GameObject("Persistent Events").AddComponent<EventManager>();
        void ActivateLoadedCombat(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "SampleScene") SceneManager.SetActiveScene(scene);
        }
        SceneManager.sceneLoaded += ActivateLoadedCombat;
        yield return SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Additive);
        SceneManager.sceneLoaded -= ActivateLoadedCombat;
        yield return null;
        Assert.AreSame(events, EventManager.Instance);
        Assert.IsNotNull(CombatManager.Instance);
        Assert.IsNotNull(StatusManager.Instance);
        Assert.AreEqual("SampleScene", DiceManager.Instance.gameObject.scene.name);
        foreach (var unit in PlayerTeamManager.Instance.GetTeam())
            Assert.AreEqual((int)unit.Character.m_nHealth, unit.Health);
        foreach (var unit in EnemyTeamManager.Instance.GetTeam())
            Assert.AreEqual((int)unit.Character.m_nHealth, unit.Health);
        var combat = SceneManager.GetSceneByName("SampleScene");
        SceneManager.SetActiveScene(previous);
        yield return SceneManager.UnloadSceneAsync(combat);
        Object.Destroy(events.gameObject);
    }

    [UnityTest]
    public IEnumerator UnloadingCombatDestroysManagersAndUnsubscribesStatuses()
    {
        var scene = SceneManager.CreateScene("CombatLifecycleTest");
        var character = ScriptableObject.CreateInstance<BaseCharacters>();
        var unitObject = new GameObject("CombatLifecycleUnit");
        SceneManager.MoveGameObjectToScene(unitObject, scene);
        unitObject.SetActive(false);
        var unit = unitObject.AddComponent<UnitController>();
        typeof(UnitController).GetField("m_baseCharacter", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(unit, character);
        typeof(UnitController).GetField("m_outline", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(unit, unitObject.AddComponent<Outline>());
        unitObject.SetActive(true);

        var managerObject = new GameObject("CombatLifecycleManager");
        SceneManager.MoveGameObjectToScene(managerObject, scene);
        var combat = managerObject.AddComponent<CombatManager>();
        combat.enabled = false;
        var statuses = managerObject.AddComponent<StatusManager>();
        statuses.ApplyStatusEffect(unit, StatusTypes.Armor, 2);
        var eventManager = EventManager.Instance;
        Assert.That(eventManager.gameObject, Is.Not.SameAs(managerObject));
        var events = (Dictionary<string, List<EventHandlerBase>>)typeof(EventManager)
            .GetField("m_dEventDictionary", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(eventManager);
        Assert.That(events[EventNames.BeforeDamageTaken], Has.Count.EqualTo(1));

        yield return SceneManager.UnloadSceneAsync(scene);
        Assert.That(CombatManager.Instance, Is.Null);
        Assert.That(StatusManager.Instance, Is.Null);
        Assert.That(eventManager, Is.Not.Null);
        Assert.That(events[EventNames.BeforeDamageTaken], Is.Empty);
        Object.Destroy(character);
        Object.Destroy(eventManager.gameObject);
    }
}
