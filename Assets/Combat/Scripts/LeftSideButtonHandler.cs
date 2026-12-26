using GameUtility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class LeftSideButtonHandler : MonoBehaviour
{
    private Button m_button;
    void Awake()
    {
        if (!m_button)
        {
            m_button = GetComponent<Button>();
            if (m_button == null)
            {
                Debug.LogError("LeftSideButtonHandler: Button component is missing.");
                gameObject.SetActive(false);
            }
        }

        CombatManager.SideButtons.Attach(SideButton.Left, m_button);
        EventManager.Register(EventNames.CancelBtnSetup, new EventHandler(CancelBtnSetup));
        EventManager.Register(EventNames.ToggleLeftSideBtn, new EventHandler<bool>(SetButtonInteractable));
    }
    void OnDestroy()
    {
        CombatManager.DetachSideButton(SideButton.Left, m_button);
        EventManager.Unregister(EventNames.CancelBtnSetup, CancelBtnSetup);
        EventManager.Unregister<bool>(EventNames.ToggleLeftSideBtn, SetButtonInteractable);
    }
    public void SetButtonText(string text)
    {
        if (m_button == null)
        {
            Debug.LogError("LeftSideButtonHandler: Button component is missing.");
            return;
        }

        TextMeshProUGUI buttonText = m_button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (buttonText == null)
        {
            Debug.LogError("LeftSideButtonHandler: Text component is missing in the button's children.");
            return;
        }
        buttonText.text = text;
    }

    public void SetButtonInteractable(bool isInteractable)
    {
        if (m_button == null)
        {
            Debug.LogError("LeftSideButtonHandler: Button component is missing.");
            return;
        }
        CombatManager.SideButtons.SetDesired(SideButton.Left, isInteractable);
    }

    public void CancelBtnSetup()
    {
        SetButtonText("Cancel");
        SetButtonInteractable(true);
        m_button.onClick.RemoveAllListeners();
        m_button.onClick.AddListener(() =>
        {
            SetButtonInteractable(false);
            EventManager.TriggerEvent(EventNames.CancelClicked);
        });
    }

}
