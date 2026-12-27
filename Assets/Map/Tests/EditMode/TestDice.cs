using System.Collections.Generic;
using GameUtility;
using UnityEngine;

namespace DungeonDice.Map.Tests
{
    /// <summary>Makes traversal dice for tests. The caller destroys what lands in <c>cleanup</c>.</summary>
    public static class TestDice
    {
        public static TraversalDice Make(List<ScriptableObject> cleanup, string name, params int[] pips)
        {
            var die = ScriptableObject.CreateInstance<TraversalDice>();
            die.m_displayName = name;
            die.m_lstPips = pips;
            cleanup.Add(die);
            return die;
        }
    }
}
