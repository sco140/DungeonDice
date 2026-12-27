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
        private Scene m_originalScene;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            m_originalScene = SceneManager.GetActiveScene();
            if (EventManager.Instance == null) new GameObject("Persistent Events").AddComponent<EventManager>();
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            Assert.IsTrue(SceneManager.SetActiveScene(SceneManager.GetSceneByName(SceneName)));
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (m_originalScene.IsValid() && m_originalScene.isLoaded) SceneManager.SetActiveScene(m_originalScene);
            var combat = SceneManager.GetSceneByName("SampleScene");
            if (combat.isLoaded) yield return SceneManager.UnloadSceneAsync(combat);
            var scene = SceneManager.GetSceneByName(SceneName);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            if (EventManager.Instance != null) Object.DestroyImmediate(EventManager.Instance.gameObject);
        }

        [UnityTest]
        public IEnumerator DirectMap_StartAndRestart_CreateIndependentParties()
        {
            var run = MapRunController.Instance;
            var first = run.State.Party as PrototypeParty;
            Assert.IsNotNull(first);
            Assert.AreEqual(3, first.Members.Count);
            var member = first.Members[0];
            member.SetHealth(1);
            Assert.AreEqual((uint)member.MaxHealth, member.Character.m_nHealth);

            run.RestartRun();
            yield return null;

            var restarted = run.State.Party as PrototypeParty;
            Assert.IsNotNull(restarted);
            Assert.AreNotSame(first, restarted);
            Assert.AreEqual(restarted.Members[0].MaxHealth, restarted.Members[0].Health);
            Assert.AreEqual(1, first.Members[0].Health);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator InvalidParty_TransitionRestoresStandInAndMapInput()
        {
            var run = MapRunController.Instance;
            var original = (PrototypeParty)run.State.Party;
            run.SetParty(new PrototypeParty(new[] { original.Members[0].Character }));
            var act = ScriptableObject.CreateInstance<ActDefinition>();
            act.startNode = 0;
            act.nodes = PrototypeAct.BuildNodes();
            run.State.EnterAct(act);
            run.State.MoveTo(2);
            LogAssert.Expect(LogType.Error, "Team PlayerTeam must have a nonempty unit array matching its character and health arrays.");
            LogAssert.Expect(LogType.Error, "Combat scene failed to load or initialize; returning to the map stand-in.");
            run.EnterCurrentNode();
            Assert.IsTrue(run.CombatHandedOff);
            float deadline = Time.realtimeSinceStartup + 15f;
            while (run.CombatHandedOff && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(run.CombatHandedOff);
            Assert.AreEqual(MapPhase.Combat, run.Phase);
            Assert.IsFalse(SceneManager.GetSceneByName("SampleScene").isLoaded);
            Assert.AreEqual(run.gameObject.scene, DiceManager.Instance.gameObject.scene);
            Assert.IsNotNull(Object.FindFirstObjectByType<CombatStandInScreen>());
            Object.Destroy(act);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TwoCombats_PreservePartyHealthAndRestoreMapAndDice()
        {
            var run = MapRunController.Instance;
            var party = (PrototypeParty)run.State.Party;
            var events = EventManager.Instance;
            var mapScene = run.gameObject.scene;
            var mapDice = DiceManager.Instance;
            Assert.IsNotNull(mapDice);
            var act = ScriptableObject.CreateInstance<ActDefinition>();
            act.startNode = 0;
            act.nodes = PrototypeAct.BuildNodes();
            run.State.EnterAct(act);

            for (int encounter = 0; encounter < 2; encounter++)
            {
                run.State.MoveTo(encounter == 0 ? 2 : 5);
                run.EnterCurrentNode();
                Assert.IsTrue(run.CombatHandedOff, "The request must be accepted synchronously.");
                float deadline = Time.realtimeSinceStartup + 15f;
                while ((CombatManager.Instance == null || !SceneManager.GetSceneByName("SampleScene").isLoaded) &&
                       Time.realtimeSinceStartup < deadline) yield return null;
                Assert.IsNotNull(CombatManager.Instance);
                yield return null;
                Assert.AreSame(events, EventManager.Instance);
                Assert.AreNotSame(mapDice, DiceManager.Instance);
                Assert.AreEqual("SampleScene", DiceManager.Instance.gameObject.scene.name);
                var combatRequest = CombatManager.Instance.EncounterData as MapCombatRequest;
                Assert.IsNotNull(combatRequest);
                Assert.AreSame(party, combatRequest.Party);
                var players = PlayerTeamManager.Instance.GetTeam();
                Assert.AreEqual(party.Members[0].Health, players[0].Health);
                Assert.AreSame(party.Members[0].Character, players[0].Character);
                players[0].TakeDamage(3);
                StatusManager.Instance.ApplyStatusEffect(players[0], StatusTypes.Armor, 2);
                foreach (var enemy in EnemyTeamManager.Instance.GetTeam()) enemy.TakeDamage(1000);
                LogAssert.Expect(LogType.Warning, "CombatResultScreen needs a button wired to CombatResultHandler.ConfirmResult.");
                yield return null;
                var result = Object.FindFirstObjectByType<CombatResultHandler>();
                Assert.IsNotNull(result);
                Assert.IsTrue(result.m_winText.gameObject.activeSelf);
                Assert.IsFalse(result.m_loseText.gameObject.activeSelf);
                Assert.AreEqual(MapPhase.Combat, run.Phase);
                Assert.IsTrue(SceneManager.GetSceneByName("SampleScene").isLoaded);
                result.ConfirmResult();

                deadline = Time.realtimeSinceStartup + 15f;
                while ((run.Phase == MapPhase.Combat || SceneManager.GetSceneByName("SampleScene").isLoaded) &&
                       Time.realtimeSinceStartup < deadline) yield return null;
                Assert.AreEqual(MapPhase.Map, run.Phase);
                Assert.IsTrue(run.State.CurrentNodeResolved);
                Assert.IsFalse(SceneManager.GetSceneByName("SampleScene").isLoaded);
                Assert.IsTrue(mapScene.isLoaded);
                Assert.AreSame(mapDice, DiceManager.Instance);
                Assert.AreSame(events, EventManager.Instance);
                Assert.IsNull(StatusManager.Instance);
                Assert.AreEqual(party.Members[0].MaxHealth - 3 * (encounter + 1), party.Members[0].Health);
            }
            Object.Destroy(act);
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
