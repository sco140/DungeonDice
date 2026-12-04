using GameUtility;
using UnityEngine;

public class EnemyTeamManager : TeamManager
{
    public static EnemyTeamManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public static void UpdateResources(Event_ResourceUpdate eventData)
    {
        if (eventData == null)
        {
            Debug.LogError("Invalid event data for ResourceUpdate event.");
            return;
        }

        if (Instance == null)
        {
            Debug.LogError("PlayerTeamManager instance is not initialized.");
            return;
        }

        EventManager.TriggerEvent(EventNames.BeforeResourceUpdate, eventData);

        Instance.m_red += eventData.red;
        Instance.m_blue += eventData.blue;
        Instance.m_yellow += eventData.yellow;

        EventManager.TriggerEvent(EventNames.AfterResourceUpdate, eventData);
    }
}
