using GameUtility;
using UnityEngine;

public class PlayerTeamManager : TeamManager
{
    public static PlayerTeamManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }
    public void Start()
    {
        EventManager.Register(
            EventNames.RequestResourceUpdate,
            new EventHandler<Event_ResourceUpdate>(UpdateResources));
    }
    public void OnDestroy()
    {
        EventManager.Unregister<Event_ResourceUpdate>(
            EventNames.RequestResourceUpdate,
            UpdateResources);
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
        
        // Send the event to all listeners to update affect this value.
        EventManager.TriggerEvent(EventNames.BeforeResourceUpdate, eventData);

        // Applying all changes to the skill resources
        // after all listeners have had a chance to modify them.
        Instance.m_red += eventData.red;
        Instance.m_blue += eventData.blue;
        Instance.m_yellow += eventData.yellow;

        EventManager.TriggerEvent(EventNames.ResourceUIUpdate, eventData);

        // Send the event to all listeners to update affect this value.
        EventManager.TriggerEvent(EventNames.AfterResourceUpdate, eventData);
    }
}
