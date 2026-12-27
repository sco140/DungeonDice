using GameUtility;
using Mono.Cecil;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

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
        if (Instance != this) return;
        EventManager.Unregister<Event_ResourceUpdate>(
            EventNames.RequestResourceUpdate,
            UpdateResources);
        Instance = null;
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
        eventData.target = Instance;
        EventManager.TriggerEventImmediate(EventNames.BeforeResourceGain, eventData);
        EventManager.TriggerEventImmediate(EventNames.BeforeResourceUpdate, eventData);

        if (eventData.Cancelled)
        {
            return;
        }

        // Applying all changes to the skill resources
        // after all listeners have had a chance to modify them.
        Instance.m_red += eventData.red;
        Instance.m_blue += eventData.blue;
        Instance.m_yellow += eventData.yellow;

        EventManager.TriggerEventImmediate(EventNames.ResourceUIUpdate, new Event_ResourceUpdate
        {
            source = null,
            red = Instance.m_red,
            blue = Instance.m_blue,
            yellow = Instance.m_yellow
        });

        EventManager.TriggerEventImmediate(EventNames.AfterResourceUpdate, eventData);
        EventManager.TriggerEventImmediate(EventNames.AfterResourceGain, eventData);
    }
}
