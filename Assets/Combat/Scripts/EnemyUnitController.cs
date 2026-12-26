using GameUtility;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(BoxCollider))]
public class EnemyUnitController : UnitController
{
    override public void OnPointerClick(PointerEventData eventData)
    {
        int unitId = CombatManager.Instance.GetUnitId(this);

        EventManager.TriggerEvent(
            EventNames.UnitClicked,
            new UnitClickedEventData { unitType = UnitType.ENEMY, unitId = unitId });
    }

    override public void Highlight()
    {
        base.Highlight();
        // Set the outline color to red for enemy units.
        m_outline.OutlineColor = Color.red;
    }
}
