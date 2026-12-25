using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonDice.Characters
{
    /// <summary>A skill that exists on paper but not in code yet. Shown on the card so the design can be read in-game.</summary>
    [Serializable]
    public class WrittenSkill
    {
        public string name;
        [TextArea] public string description;
    }

    /// <summary>
    /// One slot on the character select screen: the name, text and art around a
    /// <see cref="BaseCharacters"/> asset. Health, dice and skills are always read from that asset,
    /// never copied here, so there is one place to edit a character's numbers.
    /// Leave <see cref="character"/> empty for a character that is only written down: the card shows
    /// the text and cannot be picked. Linking the asset later is all it takes to make it playable.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterCard", menuName = "Scriptable Objects/Character Card")]
    public class CharacterCard : ScriptableObject
    {
        public string displayName;
        [Tooltip("A few words, e.g. \"Burns enemies over time\".")]
        public string role;
        [TextArea] public string description;
        public Color accent = new Color(0.3f, 0.3f, 0.36f, 1f);
        public Sprite portrait;

        [Tooltip("The real character. Empty = still in design, shown but not pickable.")]
        public BaseCharacters character;
        [Tooltip("Hide a finished character behind a lock, e.g. for unlocks later.")]
        public bool locked;

        [Tooltip("Only shown while Character is empty.")]
        public List<WrittenSkill> writtenSkills = new();

        public bool IsPickable => character != null && !locked;
    }
}
