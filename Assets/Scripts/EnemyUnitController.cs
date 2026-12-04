using GameUtility;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(BoxCollider))]
public class EnemyUnitController : UnitController
{
    override public void OnPointerClick(PointerEventData eventData)
    {
        int unitId = GameManager.Instance.GetUnitId(this);

        EventManager.TriggerEvent(
            EventNames.UnitClicked,
            new UnitClickedEventData { unitType = UnitType.ENEMY, unitId = unitId });
    }
}
