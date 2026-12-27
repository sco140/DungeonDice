using System;
using NUnit.Framework;
using UnityEngine;

namespace DungeonDice.Map.Tests
{
    public class PrototypePartyTests
    {
        private BaseCharacters m_character;

        [SetUp]
        public void SetUp()
        {
            m_character = ScriptableObject.CreateInstance<BaseCharacters>();
            m_character.m_nHealth = 20;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(m_character);
        }

        [Test]
        public void MembersHaveIndependentHealthAndDoNotChangeCharacterAsset()
        {
            var party = new PrototypeParty(new[] { m_character, m_character });
            party.Members[0].SetHealth(7);

            Assert.AreEqual(7, party.Members[0].Health);
            Assert.AreEqual(20, party.Members[1].Health);
            Assert.AreEqual(20u, m_character.m_nHealth);
        }

        [Test]
        public void RestHealsLivingMembersWithoutRevivingDefeatedMembers()
        {
            var party = new PrototypeParty(new[] { m_character, m_character });
            party.Members[0].SetHealth(17);
            party.Members[1].SetHealth(0);

            party.Rest(0.3f);

            Assert.AreEqual(20, party.Members[0].Health);
            Assert.AreEqual(0, party.Members[1].Health);
            Assert.AreEqual(20u, m_character.m_nHealth);
        }

        [Test]
        public void InvalidPartyAndRestConfigurationAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new PrototypeParty(Array.Empty<BaseCharacters>()));
            Assert.Throws<ArgumentException>(() => new PrototypeParty(new BaseCharacters[] { null }));
            m_character.m_nHealth = 0;
            Assert.Throws<ArgumentException>(() => new PrototypeParty(new[] { m_character }));
            m_character.m_nHealth = 20;
            var party = new PrototypeParty(new[] { m_character });
            Assert.Throws<ArgumentOutOfRangeException>(() => party.Rest(float.NaN));
        }
    }
}
