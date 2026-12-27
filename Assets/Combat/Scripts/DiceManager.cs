using GameUtility;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class DiceRollEntry
{
    public BaseDice Dice { get; }
    public UnitController Owner { get; }

    public DiceRollEntry(BaseDice dice, UnitController owner)
    {
        Dice = dice;
        Owner = owner;
    }
}

public sealed class DiceRollRequest
{
    public IReadOnlyList<DiceRollEntry> DiceEntries { get; }

    public DiceRollRequest(IReadOnlyList<DiceRollEntry> diceEntries)
    {
        DiceEntries = diceEntries;
    }
}

public class DiceManager : MonoBehaviour
{
    private static readonly List<DiceManager> s_managers = new List<DiceManager>();
    public static DiceManager Instance { get; private set; }

    public int m_idleTorqueStrength = 10;
    public int m_launchTorqueStrength = 20;
    public float m_spawnPadding = 100;
    public float m_downwardForce = 0.5f;
    /// <summary>
    /// A list to keep track of the retrieved resources from the dice rolls.
    /// </summary>
    private List<(UnitController owner, BaseDice.DieFace<ResourceFaceResult> face)> m_lstRetrievedResource =
        new List<(UnitController owner, BaseDice.DieFace<ResourceFaceResult> face)>();
    private readonly List<(UnitController owner, BaseDice.DieFace<BurnDamage> face)> m_lstRetrievedBurn =
        new List<(UnitController owner, BaseDice.DieFace<BurnDamage> face)>();
    private readonly List<TraversalDieResult> m_lstRetrievedTraversal = new List<TraversalDieResult>();
    private int m_settledDiceCount;
    // The diePrefab should be assigned in the Unity Inspector.
    // This is the prefab that will be instantiated when spawning dice.
    [SerializeField]
    private GameObject diePrefab;
    // The diceSpawnPoint should be assigned in the Unity Inspector.
    // This is the point where the dice will be spawned in the scene.
    [SerializeField]
    private GameObject diceSpawnPoint;
    [SerializeField]
    private float m_maxForce = 50f;
    [SerializeField]
    private float m_minForce = 5f;

    // A list to keep track of the spawned dice.
    private List<GameObject> m_spawnedDiceList = new List<GameObject>();
    private int m_activeDiceCount;
    // A flag to indicate whether the dice are currently idle.
    private bool m_isIdle = true;
    private SideButtonInputLock m_rollLock;
    private Scene m_rollScene;
    private bool m_applicationQuitting;
    private int m_rollVersion;
    internal int RollVersion => m_rollVersion;
    internal bool OwnsRoll(int version) => Instance == this && m_rollLock != null && m_rollVersion == version;

    private void OnApplicationQuit()
    {
        m_applicationQuitting = true;
    }

    private void OnEnable()
    {
        s_managers.Add(this);
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        if (gameObject.scene == SceneManager.GetActiveScene() && Instance == null)
            ActivateScene(gameObject.scene);
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        s_managers.Remove(this);
        if (Instance == this) Deactivate();
    }

    private void OnDestroy()
    {
        if (Instance == this) Deactivate();
    }

    private void OnActiveSceneChanged(Scene previous, Scene next)
    {
        if (!ActivateScene(next) && Instance != null) Instance.Deactivate();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Instance == null && scene == SceneManager.GetActiveScene()) ActivateScene(scene);
    }

    /// <summary>
    /// Selects the enabled, configured manager in a loaded scene, cancelling the previous roll.
    /// Returns false without changing ownership if none is available. Call after additive load
    /// and before requesting a roll. Changing Unity's active scene also selects its manager.
    /// </summary>
    public static bool ActivateScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return false;
        DiceManager candidate = null;
        foreach (var manager in s_managers)
        {
            if (manager != null && manager.isActiveAndEnabled && manager.gameObject.scene == scene &&
                manager.diePrefab != null && manager.diceSpawnPoint != null &&
                manager.diceSpawnPoint.scene == scene &&
                manager.diePrefab.TryGetComponent<DiceHandler>(out _) &&
                manager.diePrefab.TryGetComponent<Rigidbody>(out _))
            {
                candidate = manager;
                break;
            }
        }
        if (candidate == null) return false;
        if (Instance == candidate) return true;
        if (Instance != null) Instance.Deactivate();
        Instance = candidate;
        Physics.defaultSolverIterations = 12;
        Physics.defaultSolverVelocityIterations = 12;
        EventManager.Register(EventNames.SetUpDice, new EventHandler<DiceRollRequest>(SetUpDice));
        EventManager.Register(EventNames.LaunchDice, new EventHandler<Vector3>(LaunchDice));
        return true;
    }

    /// <summary>
    /// Cancels the current roll and relinquishes ownership if it belongs to scene.
    /// Idempotent; does not select a replacement. Call before unloading or suspending a scene.
    /// </summary>
    public static void DeactivateScene(Scene scene)
    {
        if (Instance != null && Instance.gameObject.scene == scene) Instance.Deactivate();
    }

    private void Deactivate()
    {
        CancelRoll();
        EventManager.Unregister<DiceRollRequest>(EventNames.SetUpDice, SetUpDice);
        EventManager.Unregister<Vector3>(EventNames.LaunchDice, LaunchDice);
        if (Instance == this) Instance = null;
    }

    private void OnSceneUnloaded(Scene scene)
    {
        if (scene == m_rollScene) CancelRoll();
    }

    private void CancelRoll()
    {
        var token = m_rollLock;
        m_rollVersion++;
        m_rollLock = null;
        foreach (var die in m_spawnedDiceList)
        {
            if (die == null) continue;
            if (die.TryGetComponent<DiceHandler>(out var handler)) handler.CancelPendingRoll();
            die.SetActive(false);
            if (Application.isPlaying) Destroy(die);
            else DestroyImmediate(die);
        }
        m_spawnedDiceList.Clear();
        m_lstRetrievedResource.Clear();
        m_lstRetrievedBurn.Clear();
        m_lstRetrievedTraversal.Clear();
        m_settledDiceCount = 0;
        m_activeDiceCount = 0;
        if (!m_isIdle) Physics.gravity = new Vector3(0, -9.81f, 0);
        m_isIdle = true;
        m_rollScene = default;
        if (token != null && (!m_applicationQuitting || EventManager.Instance != null)) token.Release();
    }
    // Update is called once per frame
    void Update()
    {
        if (m_activeDiceCount > 0)
        {
            for (int i = 0; i < m_activeDiceCount; i++)
            {
                if (m_spawnedDiceList[i] == null)
                {
                    CancelRoll();
                    return;
                }
            }
        }
        if (m_isIdle)
        {
            // Continuously apply torque to keep them rolling.
            for (int i = 0; i < m_activeDiceCount; i++)
            {
                var diePrefab = m_spawnedDiceList[i];
                var dieRigidBody = diePrefab.GetComponent<Rigidbody>();
                if (dieRigidBody)
                {
                    dieRigidBody.AddTorque(
                    Random.onUnitSphere * m_idleTorqueStrength,
                    ForceMode.Acceleration);
                }
                else
                {
                    Debug.LogWarning($"Die prefab [ {diePrefab.name} ] does not have a Rigidbody component.");
                }
            }
        }
    }

    public static void SetUpDice(DiceRollRequest rollRequest)
    {
        if (rollRequest == null || rollRequest.DiceEntries == null || rollRequest.DiceEntries.Count == 0)
        {
            Debug.LogError("Dice setup requires at least one die.");
            return;
        }

        if (Instance == null || Instance.diePrefab == null || Instance.diceSpawnPoint == null ||
            !Instance.diePrefab.TryGetComponent<DiceHandler>(out _) ||
            !Instance.diePrefab.TryGetComponent<Rigidbody>(out _))
        {
            Debug.LogError("Dice setup requires a manager, spawn point, and die prefab with DiceHandler and Rigidbody.");
            return;
        }
        foreach (var entry in rollRequest.DiceEntries)
        {
            if (entry == null || entry.Dice == null)
            {
                Debug.LogError("Dice setup contains an unassigned die.");
                return;
            }
        }

        Instance.m_rollVersion++;
        Instance.m_rollScene = Instance.diceSpawnPoint.scene;
        var previousLock = Instance.m_rollLock;
        Instance.m_rollLock = new SideButtonInputLock();
        Instance.m_rollLock.Acquire();
        if (previousLock != null)
        {
            previousLock.Release();
        }

        var diceList = Instance.m_spawnedDiceList;
        foreach (var oldDie in diceList)
        {
            if (oldDie != null && oldDie.TryGetComponent<DiceHandler>(out var oldHandler))
                oldHandler.CancelPendingRoll();
        }
        var diceCount = rollRequest.DiceEntries.Count;
        Instance.m_activeDiceCount = diceCount;
        Instance.m_lstRetrievedResource.Clear();
        Instance.m_lstRetrievedBurn.Clear();
        Instance.m_lstRetrievedTraversal.Clear();
        Instance.m_settledDiceCount = 0;
        if (!Instance.m_isIdle) Physics.gravity = new Vector3(0, -9.81f, 0);
        Instance.m_isIdle = true;

        var currentPosition = Instance.diceSpawnPoint.transform.position;
        currentPosition.x -= (diceCount - 1) / 2.0f * Instance.m_spawnPadding;

        for (int i = 0; i < diceCount; i++)
        {
            GameObject die;
            if (i < diceList.Count && diceList[i] != null)
            {
                die = diceList[i];
                die.SetActive(true);
            }
            else
            {
                die = Instantiate(
                    Instance.diePrefab,
                    currentPosition,
                    Quaternion.identity,
                    Instance.diceSpawnPoint.transform);
                die.name = $"Dice_{i}";
                if (i < diceList.Count) diceList[i] = die;
                else diceList.Add(die);
            }

            if (!die.TryGetComponent(out DiceHandler handler))
            {
                Debug.LogError($"Die prefab [ {die.name} ] does not have a DiceHandler component.");
            }
            else
            {
                var entry = rollRequest.DiceEntries[i];
                handler.SetDiceInfo(entry.Dice, entry.Owner);
                handler.SetRollManager(Instance);
            }

            var dieRigidBody = die.GetComponent<Rigidbody>();
            if (dieRigidBody)
            {
                dieRigidBody.useGravity = false;
                die.transform.position = currentPosition;
                dieRigidBody.position = currentPosition;
                dieRigidBody.linearVelocity = Vector3.zero;
                dieRigidBody.angularVelocity = Random.insideUnitSphere * Instance.m_idleTorqueStrength;
                dieRigidBody.WakeUp();
            }
            else
            {
                Debug.LogWarning($"Die prefab [ {die.name} ] does not have a Rigidbody component.");
            }

            currentPosition.x += Instance.m_spawnPadding;
        }

        for (int i = diceCount; i < diceList.Count; i++)
        {
            if (diceList[i] != null) diceList[i].SetActive(false);
        }

    }

    /// <summary>
    /// Launch the dice in the specified direction.
    /// </summary>
    /// <param name="toVector">Represents the direction and magnitude of the launch</param>
    public static void LaunchDice(Vector3 toVector)
    {
        if (Instance == null || Instance.m_activeDiceCount == 0)
        {
            Debug.LogWarning("No dice have been set up to launch.");
            return;
        }

        if (!Instance.m_isIdle)
        {
            Debug.LogWarning("Dice have been launched already.");
            return;
        }

        EventManager.TriggerEvent(EventNames.BeforeDiceRoll);

        var direction = toVector.normalized + (Vector3.down * Instance.m_downwardForce);
        var force = Mathf.Clamp(toVector.magnitude, Instance.m_minForce, Instance.m_maxForce);
        Debug.Log($"Launch force applied to the dice [ {force} ]");

        // Change the gravity to be stronger than the default to make the dice fall faster.
        // Note: This is a temporary change and should be reset after the dice have settled.
        // The default gravity in Unity is (0, -9.81, 0). Here we set it to (0, -12, 0) for a stronger effect.
        Physics.gravity = new Vector3(0, -12f, 0);

        // Stop applying continuous torque.
        Instance.m_isIdle = false;
        for (int i = 0; i < Instance.m_activeDiceCount; i++)
        {
            var die = Instance.m_spawnedDiceList[i];
            if (die == null)
            {
                Instance.CancelRoll();
                return;
            }
            if (!die.TryGetComponent(out DiceHandler handler))
            {
                Debug.LogWarning($"Die prefab [ {die.name} ] does not have a DiceHandler component.");
                continue;
            }

            // Launch the die with the calculated direction and force,
            // and apply a random torque for realism.
            handler.LaunchDice(
                direction * force,
                Random.insideUnitSphere * Instance.m_launchTorqueStrength);
        }
    }

    private static void CompleteSettledDie()
    {
        Instance.m_settledDiceCount++;
        if (Instance.m_settledDiceCount != Instance.m_activeDiceCount)
        {
            return;
        }

        CompleteDiceRoll();
    }

    private static void CompleteDiceRoll()
    {
        var manager = Instance;
        var completedLock = manager.m_rollLock;
        var resources = new List<(UnitController owner, BaseDice.DieFace<ResourceFaceResult> face)>(manager.m_lstRetrievedResource);
        var burns = new List<(UnitController owner, BaseDice.DieFace<BurnDamage> face)>(manager.m_lstRetrievedBurn);
        var traversal = new List<TraversalDieResult>(manager.m_lstRetrievedTraversal);
        manager.m_rollLock = null;
        manager.m_lstRetrievedResource.Clear();
        manager.m_lstRetrievedBurn.Clear();
        manager.m_lstRetrievedTraversal.Clear();
        manager.m_settledDiceCount = 0;
        manager.m_activeDiceCount = 0;
        manager.m_isIdle = true;
        Physics.gravity = new Vector3(0, -9.81f, 0);
        try
        {
            ProcessRollResults(resources, burns);
            EventManager.TriggerEvent(EventNames.AfterDiceRoll);
            if (manager != null && manager.m_rollLock == null)
            {
                EventManager.TriggerEvent(EventNames.DisableDiceLaunch);
            }
            if (traversal.Count > 0)
            {
                EventManager.TriggerEventImmediate(
                    EventNames.TraversalRollCompleted,
                    new TraversalRollResult(traversal));
            }
        }
        finally
        {
            if (completedLock != null)
            {
                completedLock.Release();
            }
        }
    }

    private static void ProcessRollResults(
        List<(UnitController owner, BaseDice.DieFace<ResourceFaceResult> face)> resourceResults,
        List<(UnitController owner, BaseDice.DieFace<BurnDamage> face)> burnResults)
    {
        var resourcesByOwner = new Dictionary<UnitController, (int red, int blue, int yellow)>();
        foreach (var entry in resourceResults)
        {
            if (!resourcesByOwner.TryGetValue(entry.owner, out var resources))
            {
                resources = (0, 0, 0);
            }

            switch (entry.face.m_type)
            {
                case ResourceFaceResult.Red:
                    resources.red += entry.face.amount;
                    break;
                case ResourceFaceResult.Blue:
                    resources.blue += entry.face.amount;
                    break;
                case ResourceFaceResult.Yellow:
                    resources.yellow += entry.face.amount;
                    break;
            }

            resourcesByOwner[entry.owner] = resources;
        }

        if (resourceResults.Count > 0)
        {
            foreach (var entry in resourcesByOwner)
            {
                Debug.Log($"Dice result Red:{entry.Value.red} | Yellow:{entry.Value.yellow} | Blue:{entry.Value.blue}");
                EventManager.TriggerEvent(EventNames.RequestResourceUpdate, new Event_ResourceUpdate
                {
                    source = entry.Key,
                    red = entry.Value.red,
                    blue = entry.Value.blue,
                    yellow = entry.Value.yellow
                });
            }

            EventManager.TriggerEvent(EventNames.AfterResourceDiceRoll);
        }

        foreach (var burnResult in burnResults)
        {
            if (burnResult.owner == null)
            {
                Debug.LogError("BurnDice result has no owning character.");
                continue;
            }

            switch (burnResult.face.m_type)
            {
                case BurnDamage.Flame:
                    if (StatusManager.Instance != null)
                    {
                        StatusManager.Instance.ApplyBurnDamage(burnResult.owner, burnResult.face.amount);
                    }
                    break;
                case BurnDamage.Extinguish:
                    if (StatusManager.Instance != null)
                    {
                        StatusManager.Instance.RemoveStack(burnResult.owner, StatusTypes.Burn);
                    }
                    break;
                case BurnDamage.Nothing:
                    break;
            }
        }

    }

    public static void ProcessDiceValue(
    string dieName,
    UnitController owner,
    BaseDice.DieFace<ResourceFaceResult> result)
    {
        Debug.Log($"Resource dice result for {dieName}, owner {owner?.name}: face {result.m_diceFaceIndex}");
        Instance.m_lstRetrievedResource.Add((owner, result));
        CompleteSettledDie();
    }

    public static void ProcessDiceValue(
        string dieName,
        UnitController owner,
        BaseDice.DieFace<BurnDamage> result)
    {
        Debug.Log($"Burn dice result for {dieName}, owner {owner?.name}: {result.m_type}, amount {result.amount}");
        Instance.m_lstRetrievedBurn.Add((owner, result));
        CompleteSettledDie();
    }

    public static void ProcessDiceValue(string dieName, TraversalDieResult result)
    {
        Debug.Log($"Traversal dice result for {dieName}: face {result.FaceIndex}, worth {result.Pips}");
        Instance.m_lstRetrievedTraversal.Add(result);
        CompleteSettledDie();
    }
}
