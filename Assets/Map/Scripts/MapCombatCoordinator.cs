using System;
using System.Collections;
using System.Collections.Generic;
using GameUtility;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DungeonDice.Map
{
    /// <summary>Keeps the map alive while a combat scene owns presentation and input.</summary>
    public sealed class MapCombatCoordinator : MonoBehaviour
    {
        private const string CombatScenePath = "Assets/Combat/Scenes/SampleScene.unity";
        private readonly List<GameObject> m_suspendedRoots = new();
        private readonly List<Behaviour> m_suspendedBehaviours = new();
        private MapRunController m_map;
        private MapCombatRequest m_request;
        private CombatManager m_combat;
        private bool m_transitioning;
        private bool m_initialized;
        private bool? m_pendingOutcome;

        private void Awake()
        {
            m_map = GetComponent<MapRunController>();
            EventManager.Register(EventNames.MapCombatRequested,
                new GameUtility.EventHandler<MapCombatRequest>(OnCombatRequested));
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            EventManager.Unregister<MapCombatRequest>(EventNames.MapCombatRequested, OnCombatRequested);
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (m_combat != null) UnsubscribeCombat(m_combat);
        }

        private void OnCombatRequested(MapCombatRequest request)
        {
            if (request == null || request.Accepted || m_transitioning || m_combat != null ||
                request.Party is not PrototypeParty || m_map == null ||
                !ReferenceEquals(m_map.State.Party, request.Party) ||
                !Application.CanStreamedLevelBeLoaded(CombatScenePath) ||
                SceneManager.GetSceneByPath(CombatScenePath).isLoaded)
                return;

            m_transitioning = true;
            m_request = request;
            m_initialized = false;
            m_pendingOutcome = null;
            request.Accept();
            StartCoroutine(LoadCombat());
        }

        private IEnumerator LoadCombat()
        {
            // Let the synchronous map request finish hiding its stand-in first.
            yield return null;
            SuspendMap();

            AsyncOperation operation = null;
            try
            {
                operation = SceneManager.LoadSceneAsync(CombatScenePath, LoadSceneMode.Additive);
            }
            catch (ArgumentException exception)
            {
                Debug.LogError($"Combat scene could not be loaded: {exception.Message}");
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogError($"Combat scene could not be loaded: {exception.Message}");
            }

            if (operation != null) yield return operation;
            var scene = SceneManager.GetSceneByPath(CombatScenePath);
            if (operation == null || !scene.isLoaded || !m_initialized)
            {
                Debug.LogError("Combat scene failed to load or initialize; returning to the map stand-in.");
                if (m_combat != null) UnsubscribeCombat(m_combat);
                DiceManager.DeactivateScene(scene);
                SceneManager.SetActiveScene(m_map.gameObject.scene);
                if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
                RestoreMap();
                m_transitioning = false;
                m_request = null;
                m_combat = null;
                m_initialized = false;
                m_pendingOutcome = null;
                m_map.CombatTransitionFailed();
                yield break;
            }
            m_transitioning = false;
            if (m_pendingOutcome.HasValue) OnCombatFinished(m_pendingOutcome.Value);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!m_transitioning || m_request == null || scene.path != CombatScenePath || mode != LoadSceneMode.Additive)
                return;

            CombatManager found = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var candidate in root.GetComponentsInChildren<CombatManager>(true))
                {
                    if (found != null)
                    {
                        Debug.LogError("Combat scene contains more than one CombatManager.");
                        candidate.enabled = false;
                        found.enabled = false;
                        return;
                    }
                    found = candidate;
                }
            }
            if (found == null)
            {
                Debug.LogError("Combat scene has no CombatManager.");
                return;
            }
            m_combat = found;
            if (!SceneManager.SetActiveScene(scene) || !DiceManager.ActivateScene(scene))
            {
                Debug.LogError("Combat scene could not acquire its configured dice manager.");
                found.enabled = false;
                return;
            }
            m_initialized = InitializeCombat(found, m_request);
            if (!m_initialized) found.enabled = false;
        }

        private bool InitializeCombat(CombatManager combat, MapCombatRequest request)
        {
            var party = (PrototypeParty)request.Party;
            var characters = new BaseCharacters[party.Members.Count];
            var health = new int[party.Members.Count];
            for (int i = 0; i < party.Members.Count; i++)
            {
                characters[i] = party.Members[i].Character;
                health[i] = party.Members[i].Health;
            }
            if (!combat.InitializeCombat(characters, health, encounterData: request)) return false;
            combat.CombatCompleted += OnCombatFinished;
            return true;
        }

        private void UnsubscribeCombat(CombatManager combat)
        {
            combat.CombatCompleted -= OnCombatFinished;
        }

        private static bool CaptureParty(PrototypeParty party)
        {
            var team = PlayerTeamManager.Instance;
            if (team == null)
            {
                Debug.LogError("Combat ended without a player team to save.");
                return false;
            }
            team.CopyTeamState(out var characters, out var health);
            if (characters.Length != party.Members.Count)
            {
                Debug.LogError("The player team changed size during combat.");
                return false;
            }
            for (int i = 0; i < characters.Length; i++)
            {
                if (characters[i] == party.Members[i].Character) continue;
                Debug.LogError($"The player character in slot {i} changed during combat.");
                return false;
            }
            for (int i = 0; i < health.Length; i++) party.Members[i].SetHealth(health[i]);
            return true;
        }

        private void OnCombatFinished(bool won)
        {
            if (m_combat == null) return;
            if (m_transitioning)
            {
                m_pendingOutcome = won;
                return;
            }
            m_pendingOutcome = null;
            m_transitioning = true;
            StartCoroutine(ReturnToMap(won));
        }

        private IEnumerator ReturnToMap(bool won)
        {
            bool saved = CaptureParty((PrototypeParty)m_request.Party);
            UnsubscribeCombat(m_combat);
            var scene = m_combat.gameObject.scene;
            DiceManager.DeactivateScene(scene);
            SceneManager.SetActiveScene(m_map.gameObject.scene);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            m_combat = null;
            m_request = null;
            m_initialized = false;
            RestoreMap();
            m_transitioning = false;
            if (saved) m_map.ReportCombatResult(won);
            else m_map.CombatTransitionFailed();
        }

        private void SuspendMap()
        {
            DiceManager.DeactivateScene(gameObject.scene);
            var ownRoot = transform.root.gameObject;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root == ownRoot || !root.activeSelf) continue;
                m_suspendedRoots.Add(root);
                root.SetActive(false);
            }
            SuspendComponents<Canvas>(ownRoot);
            SuspendComponents<GraphicRaycaster>(ownRoot);
            SuspendComponents<Camera>(ownRoot);
            SuspendComponents<AudioListener>(ownRoot);
            SuspendComponents<EventSystem>(ownRoot);
        }

        private void SuspendComponents<T>(GameObject root) where T : Behaviour
        {
            foreach (var component in root.GetComponentsInChildren<T>(true))
            {
                if (!component.enabled) continue;
                m_suspendedBehaviours.Add(component);
                component.enabled = false;
            }
        }

        private void RestoreMap()
        {
            foreach (var root in m_suspendedRoots)
                if (root != null) root.SetActive(true);
            m_suspendedRoots.Clear();
            foreach (var component in m_suspendedBehaviours)
                if (component != null) component.enabled = true;
            m_suspendedBehaviours.Clear();
            if (!DiceManager.ActivateScene(gameObject.scene))
                Debug.LogError("Map scene could not restore its configured dice manager.");
        }
    }
}
