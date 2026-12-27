using UnityEngine;
using System;
using GameUtility;

public class Event_ResourceUpdate
{
    public TeamManager target;
    public UnitController source;
    public int red = 0;
    public int blue = 0;
    public int yellow = 0;
    public bool Cancelled { get; private set; }

    public void Cancel()
    {
        Cancelled = true;
    }
}
public class TeamManager : MonoBehaviour, IHighlightObject
{
    // Skill resources
    [SerializeField]
    protected int m_red = 0;
    [SerializeField]
    protected int m_blue = 0;
    [SerializeField]
    protected int m_yellow = 0;

    [SerializeField]
    protected UnitController[] m_Units = new UnitController[3];

    protected virtual int UnitCount => m_Units?.Length ?? 0;

    protected virtual UnitController GetUnitAt(int index)
    {
        return m_Units[index];
    }

    public virtual void Highlight()
    {
        for (int i = 0; i < UnitCount; i++)
        {
            GetUnitAt(i).Highlight();
        }
    }

    public virtual void Unhighlight()
    {
        for (int i = 0; i < UnitCount; i++)
        {
            GetUnitAt(i).Unhighlight();
        }
    }

    public bool TryGetUnit(int unitId, out UnitController unit)
    {
        if (unitId < 0 || unitId >= UnitCount)
        {
            Debug.LogError($"Unit ID {unitId} is out of bounds for the team array.");
            unit = null;
            return false;
        }

        unit = GetUnitAt(unitId);
        return unit != null;
    }

    public int GetUnitId(UnitController unit)
    {
        for (int i = 0; i < UnitCount; i++)
        {
            if (GetUnitAt(i) == unit)
            {
                return i;
            }
        }

        Debug.LogError("GetUnitId: The unit is not in the team.");
        return -1;
    }

    public UnitController[] GetTeam()
    {
        return m_Units;
    }

    public void CopyTeamState(out BaseCharacters[] characters, out int[] health)
    {
        characters = new BaseCharacters[UnitCount];
        health = new int[UnitCount];
        for (int i = 0; i < UnitCount; i++)
        {
            var unit = GetUnitAt(i);
            if (unit != null)
            {
                characters[i] = unit.Character;
                health[i] = unit.Health;
            }
        }
    }

    internal bool IsDefeatedTeam()
    {
        if (UnitCount == 0) return false;
        for (int i = 0; i < UnitCount; i++)
        {
            var unit = GetUnitAt(i);
            if (unit == null || unit.Character == null || !unit.IsDefeated) return false;
        }
        return true;
    }

    public UnitController GetUnitController(int index)
    {
        if (index < 0 || index >= m_Units.Length)
        {
            Debug.LogError($"Index {index} is out of bounds for PlayerUnitController array.");
            return null;
        }
        return m_Units[index];
    }

    public Tuple<int, int, int> GetResources()
    {
        return new Tuple<int, int, int>(m_red, m_blue, m_yellow);
    }

    public bool CanAfford(Mana cost)
    {
        return m_red >= cost.m_red &&
            m_blue >= cost.m_blue &&
            m_yellow >= cost.m_yellow;
    }

    public bool TrySpend(Mana cost)
    {
        if (!CanAfford(cost))
        {
            return false;
        }

        m_red -= (int)cost.m_red;
        m_blue -= (int)cost.m_blue;
        m_yellow -= (int)cost.m_yellow;
        EventManager.TriggerEventImmediate(EventNames.ResourceUIUpdate, new Event_ResourceUpdate
        {
            source = null,
            red = m_red,
            blue = m_blue,
            yellow = m_yellow
        });
        return true;
    }
}
