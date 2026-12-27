using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonDice
{
    public class CombatResultHandler : MonoBehaviour
    {
        public TextMeshProUGUI m_winText;
        public TextMeshProUGUI m_loseText;
        private CombatManager m_combatManager;

        internal void ShowResult(CombatManager combatManager, bool won)
        {
            m_combatManager = combatManager;
            if (m_winText == null || m_loseText == null || m_winText == m_loseText ||
                !m_winText.transform.IsChildOf(transform) || !m_loseText.transform.IsChildOf(transform))
            {
                Debug.LogError("CombatResultHandler requires distinct win and lose text children.", this);
                return;
            }
            m_winText.gameObject.SetActive(won);
            m_loseText.gameObject.SetActive(!won);
            gameObject.SetActive(true);
            if (!HasConfirmationButton())
                Debug.LogWarning("CombatResultScreen needs a button wired to CombatResultHandler.ConfirmResult.", this);
        }

        private bool HasConfirmationButton()
        {
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                {
                    if (button.onClick.GetPersistentTarget(i) == this &&
                        button.onClick.GetPersistentMethodName(i) == nameof(ConfirmResult) &&
                        button.onClick.GetPersistentListenerState(i) != UnityEngine.Events.UnityEventCallState.Off)
                        return true;
                }
            }
            return false;
        }

        public void ConfirmResult()
        {
            if (m_combatManager == null) return;
            m_combatManager.ConfirmCombatResult();
        }
    }
}
