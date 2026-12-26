using GameUtility;
using System.Collections.Generic;
using UnityEngine;

public enum UnitType
{
    PLAYER = 0,
    ENEMY = 1,
    MAX
}
[RequireComponent(
    typeof(EventManager),
    typeof(UnitInteractionHandler))]
public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance { get; private set; }
    private static SideButtonInteractability s_sideButtons;
    private static EventManager s_sideButtonEventManager;
    private UnitInteractionHandler m_unitInteractionHandler;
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
            new EventHandler<SideButtonInputLock>(s_sideButtons.Acquire));
        EventManager.Register(EventNames.ReleaseSideButtonLock,
            new EventHandler<SideButtonInputLock>(s_sideButtons.Release));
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
        EventManager.Register(EventNames.EndTurn, new EventHandler(EndTurn));
        m_unitInteractionHandler = GetComponent<UnitInteractionHandler>();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            EventManager.Unregister(EventNames.EndTurn, EndTurn);
            Instance = null;
        }
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SkillMenuHandler.GetInstance().HideSkillMenu();
        StartTurn();
    }

    public void EndTurn()
    {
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
