using GameUtility;
using System.Collections.Generic;
using UnityEngine;

public enum InteractionMode
{
    DEFAULT = 0,
    SELECT_TARGET = 1,
    MAX
}
public enum TargetType
{
    SINGLE = 0,
    MULTI = 1,
    AOE = 2,
    MAX
}
public enum TargetScope
{
    ALLY = 0 << 1,
    ENEMY = 1 << 1,
    MAX
}
public class TargetRequestEventData
{
    public int m_maxTargetNumber;
    public bool m_isMaxRequired;
    /// <summary>
    /// Bitwise flags for target scope. Use TargetScope enum values to set the desired scope.
    /// </summary>
    public TargetScope m_targetScope;
    public TargetType m_targetType;
    /// <summary>
    /// Function that will be called when target requirement is met.
    /// </summary>
    public EventHandler<List<UnitController>> m_processTargetFunction;

    /// <summary>
    /// Set the target request parameters.
    /// </summary>
    /// <param name="maxTargetNumber"></param>
    /// <param name="isMaxRequired"> Forces the system to require the maximum number of targets. 
    /// If maxTargetNumber is 1, this will be automatically set to true.</param>
    /// <param name="targetScope"></param>
    /// <param name="targetType"></param>
    TargetRequestEventData(
        int maxTargetNumber, 
        bool isMaxRequired, 
        TargetScope targetScope, 
        TargetType targetType, 
        EventHandler<List<UnitController>> callback)
    {
        m_maxTargetNumber = maxTargetNumber;
        m_isMaxRequired = m_maxTargetNumber == 1 || isMaxRequired;
        m_targetScope = targetScope;
        m_targetType = targetType;
        m_processTargetFunction = callback;
    }

}
public class UnitInteractionHandler : MonoBehaviour
{
    List<UnitController> m_lstSelectedTargets = new List<UnitController>();
    List<IHighlightObject> m_lstHighlightedTargets = new List<IHighlightObject>();

    TargetRequestEventData m_currentTargetRequest;
    void Start()
    {
        EventManager.Register(
            EventNames.UnitClicked,
            new EventHandler<UnitClickedEventData>(OnUnitClicked));
    }
    
    public void OnDestroy()
    {
        EventManager.Unregister<UnitClickedEventData>(
            EventNames.UnitClicked,
            OnUnitClicked);
    }

    public InteractionMode InteractionMode { get; private set; } = InteractionMode.DEFAULT;

    public void OnUnitClicked(UnitClickedEventData eventData)
    {
        if (eventData == null)
        {
            Debug.LogError("Invalid event data for UnitClicked event.");
            return;
        }

        if (!GameManager.Instance.TryGetUnit(
            eventData.unitType,
            eventData.unitId,
            out UnitController unit))
        {
            Debug.LogError("Failed to get unit for default interaction.");
            return;
        }

        // Handle the unit click based on the interaction mode
        switch (InteractionMode)
        {
            case InteractionMode.DEFAULT:
                HandleDefaultInteraction(unit);
                Debug.Log($"Default interaction with unit ID: " +
                    $"{eventData.unitId}, " +
                    $"Type: {eventData.unitType}");
                break;
            case InteractionMode.SELECT_TARGET:
                HandleTargetInteraction(unit);
                Debug.Log($"Target interaction with unit ID: " +
                    $"{eventData.unitId}, " +
                    $"Type: {eventData.unitType}");
                break;
            default:
                Debug.LogWarning("Unhandled interaction mode.");
                break;
        }
    }

    public bool RequestTarget(TargetRequestEventData eventData)
    {
        if (InteractionMode == InteractionMode.SELECT_TARGET)
        {
            ClearTargetRequest();
        }

        var targets = FindRequestedTargets(eventData);
        
        if (targets.Count == 0)
        {
            Debug.Log("No targets were found.");
            return false;
        }

        InteractionMode = InteractionMode.SELECT_TARGET;
        m_currentTargetRequest = eventData;
        m_lstHighlightedTargets = targets;

        targets.ForEach(target =>
        {
            // Highlight the target or provide visual feedback
            // This could be a method in the UnitController to change its appearance
            target.Highlight();
        });

        EventManager.Register(
            EventNames.CancelClicked,
            new EventHandler(ClearTargetRequest));
        return true;
    }

    public void ClearTargetRequest()
    {
        // Clear request for the next one.
        m_currentTargetRequest = null;
        // unhighlight them all.
        m_lstHighlightedTargets.ForEach(item =>
        {
            item.Unhighlight();
        });

        m_lstHighlightedTargets.Clear();
        InteractionMode = InteractionMode.DEFAULT;
        // Clear any previously selected targets
        m_lstSelectedTargets.Clear();

        EventManager.Unregister(
            EventNames.CancelClicked,
            ClearTargetRequest);
    }

    private void HandleDefaultInteraction(UnitController unit)
    {
        EventManager.Register(
            EventNames.CancelClicked,
            new EventHandler(ClearTargetRequest));

        SkillMenuHandler.GetInstance().MoveToUnit(unit);
    }

    private void HandleTargetInteraction(UnitController unit)
    {
        if (m_lstSelectedTargets.Contains(unit))
        {
            // highlight the unit and remove it from the selected targets list.
            unit.Highlight();
            m_lstSelectedTargets.Remove(unit);
            return;
        }

        if (m_lstSelectedTargets.Count == m_currentTargetRequest.m_maxTargetNumber)
        {
            EventManager.Unregister(
                EventNames.CancelClicked,
                ClearTargetRequest);

            RequestComplete();
            return;
        }

        m_lstSelectedTargets.Add(unit);
        unit.Unhighlight();
    }

    public void RequestComplete()
    {
        if (m_currentTargetRequest == null)
        {
            return;
        }

        m_currentTargetRequest.m_processTargetFunction.Invoke(m_lstSelectedTargets);
        
        ClearTargetRequest();
    }

    private List<IHighlightObject> FindRequestedTargets(TargetRequestEventData eventData)
    {
        List<IHighlightObject> targets = new();

        if (InteractionMode != InteractionMode.SELECT_TARGET)
        {
            Debug.LogWarning("FindRequestedTargets called outside of SELECT_TARGET mode.");
            return targets;
        }

        if (eventData.m_targetScope.HasFlag(TargetScope.ALLY))
        {
            PlayerTeamManager.Instance.Highlight();
        }
        if (eventData.m_targetScope.HasFlag(TargetScope.ENEMY))
        {
            // Assuming you have an EnemyTeamManager similar to PlayerTeamManager
            EnemyTeamManager.Instance.Highlight();
        }

        return targets;
    }
}
