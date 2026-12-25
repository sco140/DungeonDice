using System.Linq;
using TMPro;
using UnityEngine;

namespace DungeonDice.Map
{
    /// <summary>Victory or defeat, a short summary, and a button to start again.</summary>
    public class RunEndScreen : MonoBehaviour
    {
        private TMP_Text m_title;
        private TMP_Text m_summary;
        private bool m_built;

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
            UiFactory.Vertical(background, spacing: 16f, padding: 48);
            m_title = UiFactory.Label(background, "Title", "", 56f, color: UiFactory.Accent, preferredHeight: 72f);
            m_summary = UiFactory.Label(background, "Summary", "", 24f, TextAlignmentOptions.TopLeft, preferredHeight: 360f);
            var again = UiFactory.Button(background, "NewRun", "New run", () => MapRunController.Instance?.RestartRun(), UiFactory.Accent, 30f, 72f);
            again.GetComponentInChildren<TMP_Text>().color = Color.black;
        }

        private void Refresh()
        {
            var run = MapRunController.Instance != null ? MapRunController.Instance.State : null;
            if (run == null || run.Act == null)
            {
                m_title.text = "Run over";
                m_summary.text = "";
                return;
            }

            bool won = run.Outcome == RunOutcome.Victory;
            m_title.text = won ? "Victory!" : "Defeat";
            var lines = new System.Text.StringBuilder();
            lines.AppendLine(won ? $"{run.Act.displayName} is cleared." : $"The party fell at {run.CurrentNode?.name}.");
            lines.AppendLine();
            lines.AppendLine($"Nodes visited: {run.VisitedNodes.Count} of {run.Act.nodes.Count}");
            if (run.Party != null) lines.AppendLine($"Party: {run.Party.StatusLine}");
            lines.AppendLine($"Traversal dice: {string.Join(", ", run.TraversalDice.Select(d => d.m_displayName))}");
            lines.AppendLine($"Seed: {run.Seed}");
            m_summary.text = lines.ToString();
        }
    }
}
