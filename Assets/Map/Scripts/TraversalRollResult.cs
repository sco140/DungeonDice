using System.Collections.Generic;
using System.Linq;

namespace GameUtility
{
    /// <summary>One settled traversal die: which physical face came up, and what it was worth.</summary>
    public readonly struct TraversalDieResult
    {
        public TraversalDice Die { get; }
        public int FaceIndex { get; }
        public int Pips { get; }

        public TraversalDieResult(TraversalDice die, int faceIndex)
        {
            Die = die;
            FaceIndex = faceIndex;
            Pips = die.GetPips(faceIndex);
        }
    }

    /// <summary>Payload of <see cref="EventNames.TraversalRollCompleted"/>: every traversal die in the throw.</summary>
    public sealed class TraversalRollResult
    {
        public IReadOnlyList<TraversalDieResult> Results { get; }
        public int Total => Results.Sum(r => r.Pips);
        /// <summary>"3 + 4 = 7", or "3" for one die.</summary>
        public string Breakdown => Results.Count == 1
            ? Total.ToString()
            : $"{string.Join(" + ", Results.Select(r => r.Pips))} = {Total}";

        public TraversalRollResult(IReadOnlyList<TraversalDieResult> results)
        {
            Results = results;
        }
    }
}
