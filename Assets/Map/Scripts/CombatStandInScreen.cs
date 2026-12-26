using TMPro;
using UnityEngine;

namespace DungeonDice.Map
{
    /// <summary>
    /// Shown at Combat, Elite and Boss nodes while no real combat is connected, so the whole map can
    /// be played today. It never appears once something accepts the <see cref="MapCombatRequest"/>.
    /// </summary>
    public class CombatStandInScreen : MonoBehaviour
    {
        private TMP_Text m_title;
        private bool m_built;

        private void OnEnable()
        {
            if (!m_built) Build();
            var node = MapRunController.Instance != null ? MapRunController.Instance.State.CurrentNode : null;
            m_title.text = node != null ? $"{node.name}  <size=60%>({node.type})</size>" : "Combat";
        }

        private void Build()
        {
            m_built = true;
            UiFactory.Stretch((RectTransform)transform);
            var background = UiFactory.Panel(transform, "Background", UiFactory.PanelDark);
            UiFactory.Vertical(background, spacing: 20f, padding: 60, align: TextAnchor.MiddleCenter);
            m_title = UiFactory.Label(background, "Title", "", 48f, color: UiFactory.Accent, preferredHeight: 70f);
            UiFactory.Label(background, "Explain", "Stand-in for combat. Pick how the fight ended.", 26f, color: UiFactory.TextDim, preferredHeight: 50f);
            var win = UiFactory.Button(background, "Win", "Win the fight", () => MapRunController.Instance?.ReportCombatResult(true), UiFactory.Accent, 28f, 72f);
            win.GetComponentInChildren<TMP_Text>().color = Color.black;
            UiFactory.Button(background, "Lose", "Lose the fight", () => MapRunController.Instance?.ReportCombatResult(false), UiFactory.PanelMid, 28f, 72f);
        }
    }
}
