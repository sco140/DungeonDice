using DungeonDice;
using GameUtility;
using System;
using System.Collections.Generic;
using UnityEngine;

public enum UnitType
{
    PLAYER = 0,
    ENEMY = 1,
    MAX
}
[RequireComponent(typeof(UnitInteractionHandler))]
public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance { get; private set; }
    private static SideButtonInteractability s_sideButtons;
    private static EventManager s_sideButtonEventManager;
    private UnitInteractionHandler m_unitInteractionHandler;
    [SerializeField]
    private CombatResultHandler m_combatResultHandler;
    private bool m_initializationAttempted;
    private bool m_initialized;
    private bool m_started;
    private bool m_completed;
    private bool m_won;
    private bool m_completionReported;
    public object EncounterData { get; private set; }
    public event Action<bool> CombatCompleted;
    public static SideButtonInteractability SideButtons
    {
        get
        {
            EnsureSideButtonEvents();
            return s_sideButtons;
        }
    }

    public static void DetachSideButton(SideButton side, UnityEngine.UI.Button button)
    {
        s_sideButtons?.Detach(side, button);
    }

    public static void HideSideButtonIfInitialized(SideButton side)
    {
        s_sideButtons?.SetVisibility(side, false);
    }

    public static void EnsureSideButtonEvents()
    {
        if (s_sideButtons == null)
        {
            s_sideButtons = new SideButtonInteractability();
        }
        if (s_sideButtonEventManager != null && s_sideButtonEventManager == EventManager.Instance)
        {
            return;
        }

        EventManager.Register(EventNames.AcquireSideButtonLock,
            new GameUtility.EventHandler<SideButtonInputLock>(s_sideButtons.Acquire));
        EventManager.Register(EventNames.ReleaseSideButtonLock,
            new GameUtility.EventHandler<SideButtonInputLock>(s_sideButtons.Release));
        s_sideButtonEventManager = EventManager.Instance;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSideButtons()
    {
        if (s_sideButtonEventManager != null && s_sideButtonEventManager == EventManager.Instance && s_sideButtons != null)
        {
            EventManager.Unregister<SideButtonInputLock>(EventNames.AcquireSideButtonLock, s_sideButtons.Acquire);
            EventManager.Unregister<SideButtonInputLock>(EventNames.ReleaseSideButtonLock, s_sideButtons.Release);
        }
        s_sideButtons = null;
        s_sideButtonEventManager = null;
        Instance = null;
    }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureSideButtonEvents();
        EventManager.Register(EventNames.EndTurn, new GameUtility.EventHandler(EndTurn));
        m_unitInteractionHandler = GetComponent<UnitInteractionHandler>();
        if (m_combatResultHandler != null && m_combatResultHandler.gameObject != gameObject)
            m_combatResultHandler.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            EventManager.Unregister(EventNames.EndTurn, EndTurn);
            if (Application.isPlaying) ResetSideButtons();
            else Instance = null;
        }
    }
    // Call before Start, including from SceneManager.sceneLoaded.
    public bool InitializeCombat(BaseCharacters[] playerCharacters, int[] playerHealth,
        BaseCharacters[] enemyCharacters = null, object encounterData = null)
    {
        if (m_started)
        {
            Debug.LogError("Combat must be initialized before Start.");
            return false;
        }
        m_initializationAttempted = true;
        m_initialized = false;
        EncounterData = null;
        if (playerCharacters == null || playerHealth == null)
        {
            Debug.LogError("Player characters and health are required for combat initialization.");
            return false;
        }
        if (!InitializeTeams(playerCharacters, playerHealth, enemyCharacters)) return false;
        EncounterData = encounterData;
        return true;
    }

    private bool InitializeTeams(BaseCharacters[] playerCharacters, int[] playerHealth,
        BaseCharacters[] enemyCharacters)
    {
        var player = PlayerTeamManager.Instance;
        var enemy = EnemyTeamManager.Instance;
        if (player == null || enemy == null)
        {
            Debug.LogError("Combat requires both player and enemy team managers.");
            return false;
        }
        if (enemyCharacters == null) enemyCharacters = enemy.ConfiguredCharacters;
        var seen = new HashSet<UnitController>();
        if (!ValidateTeam(player, playerCharacters, playerHealth, seen) ||
            !ValidateTeam(enemy, enemyCharacters, null, seen)) return false;

        ApplyTeam(player, playerCharacters, playerHealth);
        ApplyTeam(enemy, enemyCharacters, null);
        m_initialized = true;
        return true;
    }

    private static bool ValidateTeam(TeamManager team, BaseCharacters[] characters, int[] health,
        HashSet<UnitController> seen)
    {
        var units = team.GetTeam();
        if (units == null || units.Length == 0 ||
            (characters != null && characters.Length != units.Length) ||
            (health != null && health.Length != units.Length))
        {
            Debug.LogError($"Team {team.name} must have a nonempty unit array matching its character and health arrays.");
            return false;
        }
        for (int i = 0; i < units.Length; i++)
        {
            var unit = units[i];
            var character = characters != null ? characters[i] : (unit != null ? unit.Character : null);
            if (unit == null || !seen.Add(unit) || character == null ||
                character.m_nHealth == 0 || character.m_nHealth > int.MaxValue ||
                (health != null && (health[i] < 0 || health[i] > (int)character.m_nHealth)))
            {
                Debug.LogError($"Team {team.name} has an invalid or duplicate unit, character, maximum health, or current health at slot {i}.");
                return false;
            }
        }
        return true;
    }

    private static void ApplyTeam(TeamManager team, BaseCharacters[] characters, int[] health)
    {
        var units = team.GetTeam();
        for (int i = 0; i < units.Length; i++)
        {
            var character = characters != null ? characters[i] : units[i].Character;
            int currentHealth = health != null ? health[i] : (int)character.m_nHealth;
            units[i].InitializeCharacter(character, currentHealth);
        }
    }

    void Start()
    {
        m_started = true;
        if (!m_initializationAttempted && !InitializeTeams(null, null, null)) return;
        if (!m_initialized) return;
        var menu = SkillMenuHandler.GetInstance();
        if (menu != null) menu.HideSkillMenu();
        StartTurn();
    }

    private void LateUpdate()
    {
        if (!m_initialized || m_completed || PlayerTeamManager.Instance == null || EnemyTeamManager.Instance == null) 
            return;
        bool playersDefeated = PlayerTeamManager.Instance.IsDefeatedTeam();
        bool enemiesDefeated = EnemyTeamManager.Instance.IsDefeatedTeam();
        if (!playersDefeated && !enemiesDefeated) 
            return;
        m_completed = true;
        m_won = !playersDefeated && enemiesDefeated;
        if (m_combatResultHandler == null || m_combatResultHandler.gameObject == gameObject)
        {
            Debug.LogError("CombatManager requires a separate CombatResultHandler screen to display the outcome.");
            return;
        }
        m_combatResultHandler.ShowResult(this, m_won);
    }

    internal void ConfirmCombatResult()
    {
        if (!m_completed || m_completionReported) return;
        m_completionReported = true;
        CombatCompleted?.Invoke(m_won);
    }

    private bool OutcomePending =>
        m_initialized 
        && PlayerTeamManager.Instance != null 
        && EnemyTeamManager.Instance != null 
        && (PlayerTeamManager.Instance.IsDefeatedTeam() || EnemyTeamManager.Instance.IsDefeatedTeam());

    public void EndTurn()
    {
        if (!m_initialized || m_completed || OutcomePending) return;
        foreach (var unit in PlayerTeamManager.Instance.GetTeam())
        {
            if (unit != null)
            {
                EventManager.TriggerEventImmediate(
                    EventNames.BeforeTurnEnd,
                    new TurnEventMessage(unit));
                EventManager.TriggerEventImmediate(
                    EventNames.AfterTurnEnd,
                    new TurnEventMessage(unit));
            }
        }
        m_unitInteractionHandler.ResetInteraction();
        StartTurn();
    }

    public void StartTurn()
    {
        if (!m_initialized || m_completed || OutcomePending) return;
        EventManager.TriggerEvent(EventNames.EndTurnSetup);
        foreach (var unit in PlayerTeamManager.Instance.GetTeam())
        {
            if (unit != null)
            {
                EventManager.TriggerEventImmediate(
                    EventNames.BeforeTurnStart,
                    new TurnEventMessage(unit));
                EventManager.TriggerEventImmediate(
                    EventNames.AfterTurnStart,
                    new TurnEventMessage(unit));
            }
        }

        if (m_completed || OutcomePending) return;
        var diceEntries = new List<DiceRollEntry>();
        foreach (var unit in PlayerTeamManager.Instance.GetTeam())
        {
            if (unit == null)
            {
                Debug.LogError("The player team contains an unassigned unit controller.");
                continue;
            }

            var character = unit.Character;
            if (character == null)
            {
                Debug.LogError($"Unit {unit.name} has no BaseCharacters asset assigned.");
                continue;
            }

            if (character.m_lstDiceValues == null)
            {
                Debug.LogError($"Character {character.name} has no dice list assigned.");
                continue;
            }

            foreach (var dice in character.m_lstDiceValues)
            {
                if (dice is ResourceDice resourceDie)
                {
                    diceEntries.Add(new DiceRollEntry(resourceDie, unit));
                }
            }

            if (StatusManager.Instance != null)
            {
                int burnStacks = StatusManager.Instance.GetStackCount(unit, StatusTypes.Burn);
                for (int i = 0; i < burnStacks; i++)
                {
                    diceEntries.Add(new DiceRollEntry(ScriptableObject.CreateInstance<BurnDice>(), unit));
                }
            }
        }

        if (diceEntries.Count == 0)
        {
            Debug.LogError("The player team has no resource or burn dice to roll.");
            return;
        }

        var rollRequest = new DiceRollRequest(diceEntries);
        EventManager.TriggerEvent(EventNames.EnableDiceLaunch, rollRequest);
    }

    public bool TryGetUnit(UnitType unitType, int unitId, out UnitController unit)
    {
        unit = null;
        switch (unitType)
        {
            case UnitType.PLAYER:
                Debug.Log("Trying to get player unit with ID: " + unitId);
                return PlayerTeamManager.Instance.TryGetUnit(unitId, out unit);
            case UnitType.ENEMY:
                Debug.Log("Trying to get enemy unit with ID: " + unitId);
                return EnemyTeamManager.Instance.TryGetUnit(unitId, out unit);
            default:
                Debug.LogError($"TryGetUnit: Unrecognized unit type {unitType}");
                break;
        }
        return false;
    }
    public int GetUnitId(UnitController unit)
    {
        if (unit == null)
        {
            Debug.LogError("GetUnitId called with a null unit.");
            return -1;
        }
        
        if (unit is PlayerUnitController playerController)
        {
            return PlayerTeamManager.Instance.GetUnitId(playerController);
        }
        if (unit is EnemyUnitController enemyController)
        {
            return EnemyTeamManager.Instance.GetUnitId(enemyController);
        }

        Debug.LogError($"GetUnitId: The unit {unit.name} does not have a recognized controller.");
        return -1;
    }
}
