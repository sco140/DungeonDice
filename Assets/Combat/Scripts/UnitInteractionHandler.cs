using GameUtility;
using System;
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
[Flags]
public enum TargetScope
{
    NONE = 0,
    SELF = 1 << 0,
    ALLY = 1 << 1,
    ENEMY = 1 << 2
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
    public Action<List<UnitController>> m_callback;

    /// <summary>
    /// Set the target request parameters.
    /// </summary>
    /// <param name="maxTargetNumber">Maximum selectable targets; must be positive.</param>
    /// <param name="isMaxRequired"> Forces the system to require the maximum number of targets. 
    /// If maxTargetNumber is 1, this will be automatically set to true.</param>
    /// <param name="targetScope"></param>
    /// <param name="targetType"></param>
    public TargetRequestEventData(
        int maxTargetNumber,
        bool isMaxRequired,
        TargetScope targetScope,
        TargetType targetType,
        Action<List<UnitController>> callback)
    {
        m_maxTargetNumber = maxTargetNumber;
        m_isMaxRequired = m_maxTargetNumber == 1 || isMaxRequired;
        m_targetScope = targetScope;
        m_targetType = targetType;
        m_callback = callback;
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
            new GameUtility.EventHandler<UnitClickedEventData>(OnUnitClicked));

        EventManager.Register(
            EventNames.RequestTarget,
            new GameUtility.EventHandler<TargetRequestEventData>(RequestTarget));

        EventManager.Register(EventNames.CancelClicked, new GameUtility.EventHandler(CancelInteraction));
        EventManager.Register(EventNames.Confirm, new GameUtility.EventHandler(RequestComplete));
    }

    public void OnDestroy()
    {
        EventManager.Unregister<UnitClickedEventData>(
            EventNames.UnitClicked,
            OnUnitClicked);

        EventManager.Unregister<TargetRequestEventData>(
            EventNames.RequestTarget,
            RequestTarget);
        EventManager.Unregister(EventNames.CancelClicked, CancelInteraction);
        EventManager.Unregister(EventNames.Confirm, RequestComplete);
        CombatManager.HideSideButtonIfInitialized(SideButton.Left);
    }

    public InteractionMode InteractionMode { get; private set; } = InteractionMode.DEFAULT;

    public void OnUnitClicked(UnitClickedEventData eventData)
    {
        if (eventData == null)
        {
            Debug.LogError("Invalid event data for UnitClicked event.");
            return;
        }

        if (!CombatManager.Instance.TryGetUnit(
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

    public void RequestTarget(TargetRequestEventData eventData)
    {
        if (eventData == null || eventData.m_maxTargetNumber <= 0)
        {
            Debug.LogError("Target requests require a positive maximum target count.");
            return;
        }

        if (InteractionMode == InteractionMode.SELECT_TARGET)
        {
            ClearTargetRequest();
        }

        InteractionMode = InteractionMode.SELECT_TARGET;

        var targets = FindRequestedTargets(eventData);

        if (targets.Count == 0)
        {
            InteractionMode = InteractionMode.DEFAULT;
            Debug.Log("No targets were found.");
            return;
        }

        m_currentTargetRequest = eventData;
        m_lstHighlightedTargets = targets;

        targets.ForEach(target =>
        {
            // Highlight the target or provide visual feedback
            // This could be a method in the UnitController to change its appearance
            target.Highlight();
        });

        CombatManager.SideButtons.SetVisibility(SideButton.Left, true);
        EventManager.TriggerEvent(EventNames.ConfirmBtnSetup);
        EventManager.TriggerEvent(EventNames.CancelBtnSetup);
        SkillMenuHandler.GetInstance().HideSkillMenu();
    }

    public void ClearTargetRequest()
    {
        ClearTargetState();
        HideCancelButton();
    }

    public void ResetInteraction()
    {
        ClearTargetRequest();
        SkillMenuHandler.GetInstance().HideSkillMenu();
    }

    private void ClearTargetState()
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
    }

    private void HideCancelButton()
    {
        CombatManager.SideButtons.SetVisibility(SideButton.Left, false);
    }

    private void CancelInteraction()
    {
        bool wasSelectingTarget = InteractionMode == InteractionMode.SELECT_TARGET;
        ResetInteraction();
        if (wasSelectingTarget)
        {
            EventManager.TriggerEvent(EventNames.EndTurnSetup);
        }
    }

    private void HandleDefaultInteraction(UnitController unit)
    {
        SkillMenuHandler.GetInstance().MoveToUnit(unit);
        bool menuOpened = unit.LstSkills != null;
        CombatManager.SideButtons.SetVisibility(SideButton.Left, menuOpened);
        if (menuOpened)
        {
            EventManager.TriggerEvent(EventNames.CancelBtnSetup);
        }
    }

    private void HandleTargetInteraction(UnitController unit)
    {
        if (m_lstSelectedTargets.Contains(unit))
        {
            unit.Highlight();
            m_lstSelectedTargets.Remove(unit);
            return;
        }

        if (m_lstSelectedTargets.Count >= m_currentTargetRequest.m_maxTargetNumber)
        {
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

        var callback = m_currentTargetRequest.m_callback;
        var selectedTargets = new List<UnitController>(m_lstSelectedTargets);

        ClearTargetRequest();
        EventManager.TriggerEventImmediate(EventNames.EndTurnSetup);

        callback?.Invoke(selectedTargets);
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
            // Highlight the player team units
            PlayerTeamManager.Instance.Highlight();
            // Add player units to the targets list
            var playerTeam = PlayerTeamManager.Instance.GetTeam();
            foreach (var unit in playerTeam)
            {
                if (unit != null)
                {
                    targets.Add(unit);
                }
            }
        }

        if (eventData.m_targetScope.HasFlag(TargetScope.ENEMY))
        {
            // Highlight the enemy team units
            EnemyTeamManager.Instance.Highlight();
            // Add enemy units to the targets list
            var enemyTeam = EnemyTeamManager.Instance.GetTeam();
            foreach (var unit in enemyTeam)
            {
                if (unit != null)
                {
                    targets.Add(unit);
                }
            }
        }

        return targets;
    }
}
