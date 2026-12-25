using System.Collections.Generic;
using System.Linq;
using DungeonDice.Map;
using GameUtility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonDice.Characters
{
    /// <summary>
    /// Pick a party before the map. One card per <see cref="CharacterCard"/> in the roster; finished
    /// characters show their real health, dice and skills, unfinished ones show what is written so far.
    /// </summary>
    public class CharacterSelectScreen : MonoBehaviour
    {
        private readonly List<Button> m_cards = new();
        private readonly List<TMP_Text> m_slots = new();
        private PartySelection m_selection;
        private Button m_confirm;
        private TMP_Text m_hint;
        private bool m_built;

        public PartySelection Selection => m_selection;

        private static MapRunController Run => MapRunController.Instance;

        private void OnEnable()
        {
            m_selection = new PartySelection(Run.PartySize, Run.AllowDuplicateCharacters);
            m_selection.Changed += Refresh;
            if (!m_built) Build();
            Refresh();
        }

        private void Build()
        {
            m_built = true;
            UiFactory.Stretch((RectTransform)transform);
            var background = UiFactory.Panel(transform, "Background", UiFactory.PanelDark);
            UiFactory.Vertical(background, spacing: 16f, padding: 32);
            UiFactory.Label(background, "Title", "Choose your party", 48f, color: UiFactory.Accent, preferredHeight: 64f);
            m_hint = UiFactory.Label(background, "Hint", "", 24f, color: UiFactory.TextDim, preferredHeight: 36f);

            var cardRow = UiFactory.Group(background, "Cards");
            UiFactory.Horizontal(cardRow, spacing: 16f, padding: 0);
            UiFactory.Flexible(cardRow, 1f);
            foreach (var card in Run.Roster) m_cards.Add(BuildCard(cardRow, card));

            var slotRow = UiFactory.Group(background, "Party");
            UiFactory.Horizontal(slotRow, spacing: 16f, padding: 0);
            UiFactory.FixedHeight(slotRow, 96f);
            for (int i = 0; i < m_selection.Capacity; i++)
            {
                int slot = i;
                var button = UiFactory.Button(slotRow, $"Slot{i}", "", () => m_selection.RemoveAt(slot), UiFactory.PanelMid, 26f, 96f);
                m_slots.Add(button.GetComponentInChildren<TMP_Text>());
            }

            m_confirm = UiFactory.Button(background, "StartRun", "Start run", OnConfirm, UiFactory.Accent, 30f, 72f);
            m_confirm.GetComponentInChildren<TMP_Text>().color = Color.black;
        }

        private Button BuildCard(Transform parent, CharacterCard card)
        {
            var button = UiFactory.Button(parent, card.name, "", () => m_selection.TryAdd(card), card.IsPickable ? card.accent : UiFactory.PanelLocked, 20f, 400f);
            Destroy(button.GetComponentInChildren<TMP_Text>().gameObject);
            var column = UiFactory.Group(button.transform, "Column");
            UiFactory.Stretch(column, 10f);
            UiFactory.Vertical(column, spacing: 6f, padding: 8);

            var text = card.IsPickable ? UiFactory.TextLight : UiFactory.TextDim;
            if (card.portrait != null) UiFactory.Icon(column, "Portrait", card.portrait, 120f);
            UiFactory.Label(column, "Name", card.displayName, 30f, color: text);
            if (!string.IsNullOrEmpty(card.role)) UiFactory.Label(column, "Role", card.role, 20f, color: text);
            if (!card.IsPickable) UiFactory.Label(column, "State", card.character == null ? "IN DESIGN" : "LOCKED", 24f, color: UiFactory.TextDim);
            if (!string.IsNullOrEmpty(card.description)) UiFactory.Label(column, "Description", card.description, 16f, color: UiFactory.TextDim);

            foreach (var line in Details(card)) UiFactory.Label(column, "Detail", line, 18f, TextAlignmentOptions.TopLeft, text);
            return button;
        }

        /// <summary>Health, dice and skills from the character asset, or the written skills while there isn't one.</summary>
        public static List<string> Details(CharacterCard card)
        {
            var lines = new List<string>();
            var character = card.character;
            if (character == null)
            {
                foreach (var skill in card.writtenSkills) lines.Add($"{skill.name}: {skill.description}");
                return lines;
            }

            lines.Add($"Health {character.m_nHealth}");
            if (character.m_lstDiceValues != null)
            {
                foreach (var group in character.m_lstDiceValues.Where(d => d != null).GroupBy(d => d.name))
                    lines.Add($"{group.Count()} x {group.Key}");
            }
            if (character.m_lstSkills != null)
            {
                foreach (var skill in character.m_lstSkills.Where(s => s != null))
                {
                    string title = string.IsNullOrEmpty(skill.m_name) ? skill.name : skill.m_name;
                    string text = string.IsNullOrEmpty(skill.m_description) ? "" : $": {skill.m_description}";
                    lines.Add($"{title} ({CostLabel(skill.ManaCost)}){text}");
                }
            }
            return lines;
        }

        public static string CostLabel(Mana cost)
        {
            var parts = new List<string>();
            if (cost.m_generic > 0) parts.Add($"{cost.m_generic} any");
            if (cost.m_red > 0) parts.Add($"{cost.m_red} red");
            if (cost.m_blue > 0) parts.Add($"{cost.m_blue} blue");
            if (cost.m_yellow > 0) parts.Add($"{cost.m_yellow} yellow");
            return parts.Count > 0 ? string.Join(", ", parts) : "free";
        }

        private void Refresh()
        {
            var chosen = m_selection.Chosen;
            for (int i = 0; i < m_slots.Count; i++) m_slots[i].text = i < chosen.Count ? chosen[i].displayName : "Empty";
            for (int i = 0; i < m_cards.Count; i++) m_cards[i].interactable = m_selection.CanAdd(Run.Roster[i]);
            m_confirm.interactable = m_selection.CanConfirm;
            m_hint.text = m_selection.CanConfirm
                ? "Party ready. Click a slot to change it, or start the run."
                : $"Pick {m_selection.Capacity - chosen.Count} more.";
        }

        private void OnConfirm()
        {
            if (!m_selection.CanConfirm) return;
            var party = new RunParty(m_selection.Chosen);
            RunParty.Current = party;
            Run.StartRun(party);
        }
    }
}
