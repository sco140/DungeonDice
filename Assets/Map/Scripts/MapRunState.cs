using System;
using System.Collections.Generic;
using System.Linq;
using GameUtility;

namespace DungeonDice.Map
{
    /// <summary>The screens of a run. <see cref="MapRunController"/> shows one at a time.</summary>
    public enum MapPhase
    {
        /// <summary>Choose the party. Skipped when the controller has no roster.</summary>
        CharacterSelect,
        TraversalPick,
        Map,
        Combat,
        /// <summary>Treasure node: choose one traversal die.</summary>
        Reward,
        RunEnd,
    }

    public enum RunOutcome
    {
        None,
        Victory,
        Defeat,
    }

    /// <summary>
    /// Everything the map remembers during one run: the traversal dice owned, the act, where the
    /// party is and what it has visited. Plain C#, so it can be tested without a scene. It holds
    /// no character data beyond the optional <see cref="IMapParty"/>.
    /// </summary>
    public sealed class MapRunState
    {
        public const int TraversalPickCount = 3;

        private readonly List<TraversalDice> m_traversalDice = new();
        private readonly HashSet<int> m_visited = new();

        public MapPhase Phase { get; set; } = MapPhase.TraversalPick;
        public RunOutcome Outcome { get; private set; } = RunOutcome.None;
        public int Seed { get; private set; }
        /// <summary>Seeded RNG for everything except the physical throw.</summary>
        public RollService Rng { get; private set; }
        /// <summary>May be null: the map works without one.</summary>
        public IMapParty Party { get; set; }
        public IReadOnlyList<TraversalDice> TraversalDice => m_traversalDice;
        public bool IsActive { get; private set; }

        public ActDefinition Act { get; private set; }
        public int CurrentNodeIndex { get; private set; }
        /// <summary>True once the current node's content (combat, rest, treasure) is done and the exits open.</summary>
        public bool CurrentNodeResolved { get; private set; }
        public IReadOnlyCollection<int> VisitedNodes => m_visited;
        public MapNode CurrentNode => Act != null ? Act.Node(CurrentNodeIndex) : null;
        /// <summary>The dice on offer while <see cref="Phase"/> is Reward.</summary>
        public IReadOnlyList<TraversalDice> PendingReward { get; set; }
        /// <summary>One line about what just happened at this node, shown on the map.</summary>
        public string LastNodeSummary { get; set; }

        public void StartNewRun(int seed, IMapParty party = null)
        {
            Clear();
            Seed = seed;
            Rng = new RollService(seed);
            Party = party;
            IsActive = true;
        }

        public void SetTraversalDice(IEnumerable<TraversalDice> dice)
        {
            m_traversalDice.Clear();
            m_traversalDice.AddRange(dice.Where(d => d != null));
        }

        public void AddTraversalDie(TraversalDice die)
        {
            if (die != null) m_traversalDice.Add(die);
        }

        /// <summary>Place the party at the act's start node. Start has no content, so it is already resolved.</summary>
        public void EnterAct(ActDefinition act)
        {
            if (act == null) throw new ArgumentNullException(nameof(act));
            if (act.Node(act.startNode) == null) throw new ArgumentException($"{act.name} has no start node.", nameof(act));
            Act = act;
            m_visited.Clear();
            CurrentNodeIndex = act.startNode;
            m_visited.Add(CurrentNodeIndex);
            CurrentNodeResolved = CurrentNode.type == NodeType.Start;
            Phase = MapPhase.Map;
        }

        /// <summary>Travel to a node. Its content is unresolved until <see cref="ResolveCurrentNode"/>.</summary>
        public void MoveTo(int nodeIndex)
        {
            if (Act == null) throw new InvalidOperationException("No act entered.");
            if (Act.Node(nodeIndex) == null) throw new ArgumentOutOfRangeException(nameof(nodeIndex), nodeIndex, "no such node");
            CurrentNodeIndex = nodeIndex;
            m_visited.Add(nodeIndex);
            CurrentNodeResolved = Act.Node(nodeIndex).type == NodeType.Start;
            LastNodeSummary = null;
        }

        public void ResolveCurrentNode() => CurrentNodeResolved = true;

        public void EndRun(RunOutcome outcome)
        {
            Outcome = outcome;
            Phase = MapPhase.RunEnd;
        }

        /// <summary>Forget the run.</summary>
        public void Clear()
        {
            m_traversalDice.Clear();
            m_visited.Clear();
            Act = null;
            CurrentNodeIndex = 0;
            CurrentNodeResolved = false;
            PendingReward = null;
            LastNodeSummary = null;
            Party = null;
            Outcome = RunOutcome.None;
            IsActive = false;
            Phase = MapPhase.TraversalPick;
        }
    }
}
