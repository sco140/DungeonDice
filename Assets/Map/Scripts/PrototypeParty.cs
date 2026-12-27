using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DungeonDice.Map
{
    public sealed class PrototypeParty : IMapParty
    {
        public sealed class Member
        {
            public BaseCharacters Character { get; }
            public int Health { get; private set; }
            public int MaxHealth => (int)Character.m_nHealth;

            public Member(BaseCharacters character)
            {
                Character = character;
                Health = MaxHealth;
            }

            public void SetHealth(int health)
            {
                Health = Mathf.Clamp(health, 0, MaxHealth);
            }
        }

        private readonly List<Member> m_members;
        public IReadOnlyList<Member> Members => m_members;
        public string StatusLine => string.Join(" | ", m_members.Select(member =>
            $"{member.Character.name} {member.Health}/{member.MaxHealth}"));

        public PrototypeParty(IEnumerable<BaseCharacters> characters)
        {
            if (characters == null) throw new ArgumentNullException(nameof(characters));
            m_members = new List<Member>();
            foreach (var character in characters)
            {
                if (character == null || character.m_nHealth == 0 || character.m_nHealth > int.MaxValue)
                    throw new ArgumentException("Every party member requires a character with valid positive health.", nameof(characters));
                m_members.Add(new Member(character));
            }
            if (m_members.Count == 0) throw new ArgumentException("The party must have at least one member.", nameof(characters));
        }

        public string Rest(float fraction)
        {
            if (float.IsNaN(fraction) || float.IsInfinity(fraction) || fraction < 0f || fraction > 1f)
                throw new ArgumentOutOfRangeException(nameof(fraction));
            long total = 0;
            foreach (var member in m_members)
            {
                if (member.Health == 0) continue;
                int previous = member.Health;
                long healed = (long)Math.Ceiling(member.MaxHealth * (double)fraction);
                member.SetHealth((int)Math.Min(member.MaxHealth, member.Health + healed));
                total += member.Health - previous;
            }
            return $"Rested: restored {total} health.";
        }
    }
}
