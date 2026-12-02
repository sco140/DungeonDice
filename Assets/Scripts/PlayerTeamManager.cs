using GameUtility;
using System;
using System.Collections.Generic;
using UnityEngine;

public class Event_ResourceUpdate
{
    public int red = 0;
    public int blue = 0;
    public int yellow = 0;
}

public class PlayerTeamManager : MonoBehaviour
{
    public static PlayerTeamManager Instance { get; private set; }

    // Skill resources
    [SerializeField]
    private int m_red = 0;
    [SerializeField]
    private int m_blue = 0;
    [SerializeField]
    private int m_yellow = 0;
    [SerializeField]
    GameObject m_UiSkillMenu;
    [SerializeField]
    PlayerUnitController[] m_PlayerUnitController = new PlayerUnitController[3];

    /// @region Getters and Setters

    /// <summary>
    /// Gets the characters assigned to the player's unit controllers.
    /// </summary>
    public static IReadOnlyList<BaseCharacters> GetTeamCharacters()
    {
        var characters = new List<BaseCharacters>();
        foreach (var controller in Instance.m_PlayerUnitController)
        {
            if (controller != null)
            {
                characters.Add(controller.Character);
            }
        }

        return characters;
    }
    /// <summary>
    /// Returns the current skill resources as a tuple of (red, blue, yellow).
    /// </summary>
    /// <returns>Red, Blue, Yellow</returns>
    public static Tuple<int, int, int> GetResources()
    {
        return new Tuple<int, int, int>(Instance.m_red, Instance.m_blue, Instance.m_yellow);
    }
    /// @endregion

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {

    }
    /// <summary>
    /// TODO: Consider creating a class to control the skill menu and its interactions with the player unit controllers,
    ///       instead of having the PlayerTeamManager directly manage it.
    /// </summary>
    public static GameObject GetSkillMenu()
    {
        return Instance.m_UiSkillMenu;
    }
    public static PlayerUnitController GetPlayerUnitController(int index)
    {
        if (index < 0 || index >= Instance.m_PlayerUnitController.Length)
        {
            Debug.LogError($"Index {index} is out of bounds for PlayerUnitController array.");
            return null;
        }
        return Instance.m_PlayerUnitController[index];
    }
    public static PlayerUnitController[] GetTeam()
    {
        return Instance.m_PlayerUnitController;
    }
    public static void UpdateResources(Event_ResourceUpdate eventData)
    {
        // Send the event to all listeners to update affect this value.
        EventManager.TriggerEvent(EventNames.BeforeResourceUpdate, eventData);

        // Applying all changes to the skill resources
        // after all listeners have had a chance to modify them.
        Instance.m_red = eventData.red;
        Instance.m_blue = eventData.blue;
        Instance.m_yellow = eventData.yellow;

        EventManager.TriggerEvent(EventNames.ResourceUIUpdate, eventData);

        // Send the event to all listeners to update affect this value.
        EventManager.TriggerEvent(EventNames.AfterResourceUpdate, eventData);
    }

    public bool TryGetUnit(int unitId, out GameObject unit)
    {
        if (unitId < 0 || unitId >= m_PlayerUnitController.Length)
        {
            Debug.LogError($"Unit ID {unitId} is out of bounds for PlayerUnitController array.");
            unit = null;
            return false;
        }
        unit = m_PlayerUnitController[unitId].gameObject;
        return true;
    }

    public static void MoveSkillMenu(UnitController unit)
    {
        Instance.m_UiSkillMenu.SetActive(true);

        Instance.m_UiSkillMenu.transform.position = 
            unit.m_objSkillMenuPosition.transform.position;
    }
    /// <summary>
    /// Gets the index of the specified player unit controller in the team.
    /// </summary>
    /// <param name="playerController">The player unit controller to locate.</param>
    /// <returns>
    /// The zero-based index of the player unit controller,
    /// or -1 if it is not in the team.
    /// </returns>
    public int GetUnitId(PlayerUnitController playerController)
    {
        for (int i = 0; i < Instance.m_PlayerUnitController.Length; i++)
        {
            if (Instance.m_PlayerUnitController[i] == playerController)
            {
                return i;
            }
        }
        Debug.LogError("GetUnitId: The player controller is not in the team.");
        return -1;
    }
}
