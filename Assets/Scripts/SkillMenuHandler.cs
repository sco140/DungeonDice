using GameUtility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillMenuHandler : MonoBehaviour
{
    public Button[] m_SkillButton = new Button[4];
    Canvas m_Canvas;
    public void Start()
    {
        m_Canvas = GetComponent<Canvas>();
        if (m_Canvas == null)
        {
            Debug.LogError("SkillMenuHandler: Canvas component is missing.");
            gameObject.SetActive(false);
        }
        EventManager.Register(EventNames.UnitClicked,
            new EventHandler<UnitClickedEventData>(OnUnitClicked));
        EventManager.Register(EventNames.CancelClicked,
            new EventHandler(OnCancelClicked));
    }
    public void OnDestroy()
    {
        EventManager.Unregister<UnitClickedEventData>(
            EventNames.UnitClicked,
            OnUnitClicked);
        EventManager.Unregister(
            EventNames.CancelClicked,
            OnCancelClicked);
    }
    private void OnUnitClicked(UnitClickedEventData eventData)
    {
        if (!GameManager.Instance.TryGetUnit(
            eventData.unitType,
            eventData.unitId,
            out GameObject unit))
        {
            Debug.LogError("Failed to get unit.");
            return;
        }

        if (unit.TryGetComponent(out UnitController playerUnitController))
        {
            SetPosition(playerUnitController.m_objSkillMenuPosition.transform.position);
            DisplaySkillMenu(playerUnitController);
        }
        else
        {
            Debug.LogError("The clicked unit is not a player unit.");
        }
    }
    private void OnCancelClicked()
    {
        // TODO:Handle the cancel click event here, e.g., hide the skill menu.
        EventManager.Unregister<UnitClickedEventData>(
            EventNames.UnitClicked,
            OnUnitClicked);
    }
    public void SetPosition(Vector3 position)
    {
        transform.position = position;
    }
    public void DisplaySkillMenu(UnitController unitController)
    {
        foreach (var button in m_SkillButton)
        {
            if (button == null)
            {
                continue;
            }

            if (unitController.LstSkills == null)
            {
                HideSkillMenu();
                return;
            }

            string buttonText = button.GetComponentInChildren<TextMeshProUGUI>().text;
            string skillName = unitController.LstSkills[System.Array.IndexOf(m_SkillButton, button)]?.name;
            if (string.IsNullOrEmpty(skillName))
            {
                Debug.LogWarning($"Skill at index {System.Array.IndexOf(m_SkillButton, button)} is null or has no name.");
                button.enabled = false;
            }
            else
            {
                Debug.Log($"Setting button text to skill name: {skillName}");
                button.GetComponentInChildren<TextMeshProUGUI>().text = skillName ?? buttonText;
                button.enabled = true;
            }
        }

        m_Canvas.enabled = true;
    }

    public void HideSkillMenu()
    {
        m_Canvas.enabled = false;
    }
}
