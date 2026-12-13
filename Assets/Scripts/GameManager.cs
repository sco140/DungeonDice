using GameUtility;
using System.Collections.Generic;
using UnityEngine;

public enum UnitType
{
    PLAYER = 0,
    ENEMY = 1,
    MAX
}
[RequireComponent(typeof(EventManager), typeof(UnitInteractionHandler))]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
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

        StartTurn();
    }

    public void StartTurn()
    {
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
