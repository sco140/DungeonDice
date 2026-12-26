using GameUtility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class RightSideButtonHandler : MonoBehaviour
{
    private Button m_button;
    void Awake()
    {
        if (!m_button)
        {
            m_button = GetComponent<Button>();
            if (m_button == null)
            {
                Debug.LogError("RightSideButtonHandler: Button component is missing.");
                gameObject.SetActive(false);
            }
        }

        CombatManager.SideButtons.Attach(SideButton.Right, m_button);
        EventManager.Register(EventNames.EndTurnSetup, new EventHandler(EndTurnSetup));

        EventManager.Register(EventNames.ConfirmBtnSetup, new EventHandler(ConfirmBtnSetup));

        EventManager.Register(EventNames.ToggleRightSideBtn, new EventHandler<bool>(SetButtonInteractable));
    }
    void OnDestroy()
    {
        CombatManager.DetachSideButton(SideButton.Right, m_button);
        EventManager.Unregister(EventNames.EndTurnSetup, EndTurnSetup);
        EventManager.Unregister(EventNames.ConfirmBtnSetup, ConfirmBtnSetup);
        EventManager.Unregister<bool>(EventNames.ToggleRightSideBtn, SetButtonInteractable);
    }
    public void SetButtonText(string text)
    {
        if (m_button == null)
        {
            Debug.LogError("RightSideButtonHandler: Button component is missing.");
            return;
        }
        
        TextMeshProUGUI buttonText = m_button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (buttonText == null)
        {
            Debug.LogError("RightSideButtonHandler: Text component is missing in the button's children.");
            return;
        }
        buttonText.text = text;
    }
    public void SetButtonInteractable(bool isInteractable)
    {
        if (m_button == null)
        {
            Debug.LogError("RightSideButtonHandler: Button component is missing.");
            return;
        }
        CombatManager.SideButtons.SetDesired(SideButton.Right, isInteractable);
    }
    public void EndTurnSetup()
    {
        SetButtonText("End Turn");
        SetButtonInteractable(true);
        m_button.onClick.RemoveAllListeners();
        m_button.onClick.AddListener(()=>
        {
            SetButtonInteractable(false);
            EventManager.TriggerEvent(EventNames.EndTurn);
        });
    }
    public void ConfirmBtnSetup()
    {
        SetButtonText("Confirm");
        SetButtonInteractable(true);
        m_button.onClick.RemoveAllListeners();
        m_button.onClick.AddListener(() =>
        {
            SetButtonInteractable(false);
            EventManager.TriggerEvent(EventNames.Confirm);
        });
    }
}
