using System;
using System.Collections.Generic;

namespace DungeonDice.Characters
{
    /// <summary>The rules of the select screen, without any UI: fill every slot with pickable characters.</summary>
    public sealed class PartySelection
    {
        private readonly List<CharacterCard> m_chosen = new();

        public int Capacity { get; }
        /// <summary>Whether the same character can be taken twice. On for now, since only one character is finished.</summary>
        public bool AllowDuplicates { get; }
        public IReadOnlyList<CharacterCard> Chosen => m_chosen;
        public bool IsFull => m_chosen.Count >= Capacity;
        public bool CanConfirm => m_chosen.Count == Capacity;

        public event Action Changed;

        public PartySelection(int capacity, bool allowDuplicates)
        {
            Capacity = capacity;
            AllowDuplicates = allowDuplicates;
        }

        public bool CanAdd(CharacterCard card) =>
            card != null && card.IsPickable && !IsFull && (AllowDuplicates || !m_chosen.Contains(card));

        public bool TryAdd(CharacterCard card)
        {
            if (!CanAdd(card)) return false;
            m_chosen.Add(card);
            Changed?.Invoke();
            return true;
        }

        public bool RemoveAt(int slot)
        {
            if (slot < 0 || slot >= m_chosen.Count) return false;
            m_chosen.RemoveAt(slot);
            Changed?.Invoke();
            return true;
        }
    }
}
