using UnityEngine;
using GameUtility;

public enum InteractionMode
{
    DEFAULT = 0,
    TARGET = 1,
    MAX
}
public class UnitInteractionHandler : MonoBehaviour
{
    void Start()
    {
        EventManager.Register(
            EventNames.UnitClicked, 
            new EventHandler<UnitClickedEventData>(OnUnitClicked));
    }

    public InteractionMode InteractionMode { get; private set; } = InteractionMode.DEFAULT;

    public void OnUnitClicked(UnitClickedEventData eventData)
    {
        if (eventData == null)
        {
            Debug.LogError("Invalid event data for UnitClicked event.");
            return;
        }
        // Handle the unit click based on the interaction mode
        switch (InteractionMode)
        {
            case InteractionMode.DEFAULT:
                HandleDefaultInteraction(eventData);
                break;
            case InteractionMode.TARGET:
                HandleTargetInteraction(eventData);
                break;
            default:
                Debug.LogWarning("Unhandled interaction mode.");
                break;
        }
    }

    public bool RequestTarget()
    {
        InteractionMode = InteractionMode.TARGET;
        return true;
    }

    public void CancelTargetRequest()
    {
        InteractionMode = InteractionMode.DEFAULT;
    }

    private void HandleDefaultInteraction(UnitClickedEventData eventData)
    {
        if (GameManager.Instance.TryGetUnit(
            eventData.unitType, 
            eventData.unitId, 
            out GameObject unit))
        {
            // Implement default interaction logic here
            Debug.Log($"Default interaction with unit ID: {eventData.unitId}, Type: {eventData.unitType}");
        }
    }

    private void HandleTargetInteraction(UnitClickedEventData eventData)
    {
        // Implement target interaction logic here
        Debug.Log($"Target interaction with unit ID: {eventData.unitId}, Type: {eventData.unitType}");
    }
}
