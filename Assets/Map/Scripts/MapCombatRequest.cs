namespace DungeonDice.Map
{
    /// <summary>
    /// Payload of <c>EventNames.MapCombatRequested</c>, sent when the player enters a Combat, Elite
    /// or Boss node. Call <see cref="Accept"/> in the handler to take over: the map hides itself and
    /// waits for <see cref="MapRunController.ReportCombatResult"/>. If nobody accepts, the map shows
    /// its stand-in Win / Lose screen.
    /// </summary>
    public sealed class MapCombatRequest
    {
        public string NodeName { get; }
        /// <summary>Combat, Elite or Boss.</summary>
        public NodeType NodeType { get; }
        public IMapParty Party { get; }
        /// <summary>Seeded per run; use it to pick enemies so a run can be replayed.</summary>
        public RollService Rng { get; }
        public bool Accepted { get; private set; }

        public MapCombatRequest(string nodeName, NodeType nodeType, IMapParty party, RollService rng)
        {
            NodeName = nodeName;
            NodeType = nodeType;
            Party = party;
            Rng = rng;
        }

        public void Accept() => Accepted = true;
    }
}
