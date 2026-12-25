using System.Collections;
using System.Linq;
using GameUtility;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DungeonDice.Map.Tests
{
    /// <summary>
    /// The real scene with real physics: pick dice, throw two at the first fork, choose a path,
    /// play the node, and come back to the map.
    /// </summary>
    public class MapFlowTests
    {
        private const string SceneName = "MapPrototype";
        private const float SettleTimeout = 25f;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (DiceManager.Instance != null) Object.DestroyImmediate(DiceManager.Instance.gameObject);
            var scene = SceneManager.GetSceneByName(SceneName);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            if (EventManager.Instance != null) Object.DestroyImmediate(EventManager.Instance.gameObject);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PickDice_RollFork_Travel_PlayNode_Return()
        {
            var run = MapRunController.Instance;
            Assert.IsNotNull(run);
            run.StartRun(null);
            yield return null;

            var pick = Object.FindFirstObjectByType<TraversalPickScreen>();
            Assert.AreEqual(4, pick.CardButtons.Count);
            for (int i = 0; i < 3; i++) pick.CardButtons[i].onClick.Invoke();
            pick.ConfirmButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(MapPhase.Map, run.Phase);

            var map = Object.FindFirstObjectByType<MapScreen>();
            map.ToggleDie(0);
            map.ToggleDie(1);
            map.StartForkRoll();
            Assert.IsTrue(map.AwaitingRoll);
            yield return null;

            DiceManager.LaunchDice(new Vector3(3f, 0f, 40f));
            float deadline = Time.time + SettleTimeout;
            while (map.AwaitingRoll && Time.time < deadline) yield return null;
            Assert.IsFalse(map.AwaitingRoll, "the dice settled and the map heard about it");
            Assert.That(map.LastTotal, Is.InRange(4, 7), "Low Road (1-3) plus Steady (3-4)");
            Assert.IsTrue(map.UnlockedTargets.Contains(2), "the lowest path is always open");

            map.ChooseTarget(2); // Drowned Hall, a Combat node
            Assert.AreEqual(2, run.State.CurrentNodeIndex);
            map.EnterNode();
            yield return null;
            Assert.AreEqual(MapPhase.Combat, run.Phase);
            Assert.IsFalse(run.CombatHandedOff, "nothing took the fight, so the stand-in is showing");

            run.ReportCombatResult(true);
            yield return null;
            Assert.AreEqual(MapPhase.Map, run.Phase);
            Assert.IsTrue(run.State.CurrentNodeResolved);
        }
    }
}
