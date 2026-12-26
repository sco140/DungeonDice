using System;
using System.Collections.Generic;
using System.Linq;
using DungeonDice.Map;
using UnityEngine;

namespace DungeonDice.Characters
{
    /// <summary>One chosen character and its health for this run. The asset itself is never modified.</summary>
    public sealed class PartyMember
    {
        public string Name { get; }
        public BaseCharacters Character { get; }
        public int MaxHealth => (int)Character.m_nHealth;
        public int CurrentHealth { get; private set; }
        public bool IsAlive => CurrentHealth > 0;

        public PartyMember(string name, BaseCharacters character)
        {
            if (character == null) throw new ArgumentNullException(nameof(character));
            Name = name;
            Character = character;
            CurrentHealth = MaxHealth;
        }

        public void SetHealth(int health) => CurrentHealth = Mathf.Clamp(health, 0, MaxHealth);

        /// <summary>Returns how much was actually healed. The fallen stay down.</summary>
        public int Heal(int amount)
        {
            if (!IsAlive) return 0;
            int before = CurrentHealth;
            SetHealth(CurrentHealth + Mathf.Max(0, amount));
            return CurrentHealth - before;
        }
    }

    /// <summary>
    /// The party for one run. It carries health from fight to fight, which UnitController can't do
    /// because it resets in Awake. <see cref="Current"/> survives scene changes, so a combat scene can
    /// pick the party up through <see cref="CombatPartyLoader"/>.
    /// </summary>
    public sealed class RunParty : IMapParty
    {
        public static RunParty Current { get; set; }

        public IReadOnlyList<PartyMember> Members { get; }

        public RunParty(IEnumerable<CharacterCard> cards)
        {
            Members = cards.Select(c => new PartyMember(c.displayName, c.character)).ToList();
        }

        public string StatusLine => string.Join("    ", Members.Select(m => $"{m.Name} {m.CurrentHealth}/{m.MaxHealth}"));

        public string Rest(float fraction)
        {
            var parts = new List<string>();
            foreach (var member in Members)
            {
                int healed = member.Heal(Mathf.RoundToInt(member.MaxHealth * fraction));
                if (healed > 0) parts.Add($"{member.Name} +{healed}");
            }
            return parts.Count > 0 ? $"Rested: {string.Join(", ", parts)}." : "Rested, but nobody needed healing.";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCurrent() => Current = null;
    }
}
