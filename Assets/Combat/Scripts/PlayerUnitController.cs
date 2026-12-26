using GameUtility;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(BoxCollider))]
public class PlayerUnitController : UnitController
{
    override public void OnPointerClick(PointerEventData eventData)
    {
        int unitId = CombatManager.Instance.GetUnitId(this);
        
        EventManager.TriggerEvent(
            EventNames.UnitClicked, 
            new UnitClickedEventData { unitType = UnitType.PLAYER, unitId = unitId });
    }

    override public void Highlight()
    {
        base.Highlight();
        // Set the outline color to yellow for player units.
        m_outline.OutlineColor = Color.yellow; 
    }
}
