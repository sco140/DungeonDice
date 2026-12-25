using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace DungeonDice.Characters.Tests
{
    public class PartyTests
    {
        private readonly List<ScriptableObject> m_created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var so in m_created) Object.DestroyImmediate(so);
            m_created.Clear();
        }

        private CharacterCard Card(string name, uint health = 50, bool inCode = true)
        {
            var card = ScriptableObject.CreateInstance<CharacterCard>();
            card.displayName = name;
            m_created.Add(card);
            if (inCode)
            {
                card.character = ScriptableObject.CreateInstance<BaseCharacters>();
                card.character.m_nHealth = health;
                m_created.Add(card.character);
            }
            return card;
        }

        [Test]
        public void WrittenOnlyAndLockedCharacters_CannotBePicked()
        {
            var selection = new PartySelection(3, true);
            var locked = Card("Locked");
            locked.locked = true;
            Assert.IsFalse(selection.TryAdd(Card("On paper", inCode: false)));
            Assert.IsFalse(selection.TryAdd(locked));
            Assert.IsFalse(selection.TryAdd(null));
            Assert.IsTrue(selection.TryAdd(Card("Mage")));
        }

        [Test]
        public void Selection_FillsUp_FreesSlots_AndCanForbidDuplicates()
        {
            var mage = Card("Mage");
            var open = new PartySelection(2, true);
            Assert.IsTrue(open.TryAdd(mage));
            Assert.IsTrue(open.TryAdd(mage));
            Assert.IsTrue(open.CanConfirm);
            Assert.IsFalse(open.TryAdd(mage), "the party is full");
            Assert.IsTrue(open.RemoveAt(0));
            Assert.IsFalse(open.CanConfirm);

            var strict = new PartySelection(2, false);
            Assert.IsTrue(strict.TryAdd(mage));
            Assert.IsFalse(strict.TryAdd(mage), "duplicates are off");
        }

        [Test]
        public void Rest_HealsUpToMax_AndSkipsTheFallen()
        {
            var party = new RunParty(new[] { Card("A"), Card("B"), Card("C") });
            party.Members[0].SetHealth(20);
            party.Members[1].SetHealth(45);
            party.Members[2].SetHealth(0);
            Assert.AreEqual("Rested: A +15, B +5.", party.Rest(0.3f));
            Assert.AreEqual("A 35/50    B 50/50    C 0/50", party.StatusLine);
        }

        [Test]
        public void Damage_NeverTouchesTheCharacterAsset()
        {
            var card = Card("Mage");
            new RunParty(new[] { card }).Members[0].SetHealth(1);
            Assert.AreEqual(50, card.character.m_nHealth);
        }
    }
}
