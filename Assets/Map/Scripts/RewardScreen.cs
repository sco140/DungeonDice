using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonDice.Map
{
    /// <summary>Treasure node: one card per traversal die on offer. Clicking a card takes it and returns to the map.</summary>
    public class RewardScreen : MonoBehaviour
    {
        private readonly List<Button> m_optionButtons = new();
        private TMP_Text m_subtitle;
        private RectTransform m_row;
        private bool m_built;

        public IReadOnlyList<Button> OptionButtons => m_optionButtons;

        private void OnEnable()
        {
            if (!m_built) Build();
            Refresh();
        }

        private void Build()
        {
            m_built = true;
            UiFactory.Stretch((RectTransform)transform);
            var background = UiFactory.Panel(transform, "Background", UiFactory.PanelDark);
            UiFactory.Vertical(background, spacing: 16f, padding: 32);
            UiFactory.Label(background, "Title", "Treasure", 48f, color: UiFactory.Accent, preferredHeight: 64f);
            m_subtitle = UiFactory.Label(background, "Subtitle", "", 24f, color: UiFactory.TextDim, preferredHeight: 36f);
            m_row = UiFactory.Group(background, "Options");
            UiFactory.Horizontal(m_row, spacing: 16f, padding: 0);
            UiFactory.Flexible(m_row, 1f);
        }

        private void Refresh()
        {
            UiFactory.DestroyChildren(m_row);
            m_optionButtons.Clear();
            var run = MapRunController.Instance != null ? MapRunController.Instance.State : null;
            var offer = run?.PendingReward;
            if (offer == null)
            {
                m_subtitle.text = "Nothing here.";
                return;
            }

            m_subtitle.text = $"{run.CurrentNode?.name}: choose one die to keep.";
            for (int i = 0; i < offer.Count; i++)
            {
                int index = i;
                var die = offer[i];
                var card = UiFactory.Button(m_row, $"Option{i}", "", () => MapRunController.Instance?.ChooseReward(index), UiFactory.PanelMid, 20f, 300f);
                var oldLabel = card.GetComponentInChildren<TMP_Text>();
                if (oldLabel != null) Destroy(oldLabel.gameObject);
                var column = UiFactory.Group(card.transform, "Column");
                UiFactory.Stretch(column, 12f);
                UiFactory.Vertical(column, spacing: 8f, padding: 8);
                UiFactory.Label(column, "Name", die.m_displayName, 32f);
                UiFactory.Label(column, "Faces", string.Join("  ", die.m_lstPips), 26f);
                UiFactory.Label(column, "Mean", $"average {ForkOdds.Mean(die):0.0}", 20f, color: UiFactory.TextDim);
                m_optionButtons.Add(card);
            }
        }
    }
}
