using System;
using UnityEngine;

namespace GameUtility
{
    /// <summary>
    /// A die rolled on the map instead of in combat. Each physical face is worth a number, and the
    /// numbers don't have to be 1-6: a "Low Road" die reads 1,1,2,2,3,3. The mesh still shows
    /// ordinary pips, so the UI prints what each face was worth.
    /// </summary>
    [CreateAssetMenu(
        fileName = "TraversalDice",
        menuName = "Scriptable Objects/TraversalDice")]
    public class TraversalDice : BaseDice
    {
        public const int FaceCount = 6;

        public string m_displayName;

        [Tooltip("What each physical face (1-6, in order) is worth on the map.")]
        public int[] m_lstPips = new int[FaceCount] { 1, 2, 3, 4, 5, 6 };

        /// <param name="faceIndex">1-6, as read by DiceHandler.</param>
        public int GetPips(int faceIndex)
        {
            if (m_lstPips == null || m_lstPips.Length != FaceCount)
            {
                Debug.LogError($"Traversal die {name} needs exactly {FaceCount} faces.");
                return 0;
            }
            if (faceIndex < 1 || faceIndex > FaceCount)
            {
                throw new ArgumentOutOfRangeException(nameof(faceIndex), faceIndex, "Face index must be 1-6.");
            }
            return m_lstPips[faceIndex - 1];
        }
    }
}
