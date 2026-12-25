namespace DungeonDice.Map
{
    /// <summary>
    /// All the map needs to know about the party. The map never touches BaseCharacters or
    /// UnitController; whoever owns the characters implements this and passes it to
    /// <see cref="MapRunController.SetParty"/>. With no party set, the map still plays: Rest nodes
    /// just have nobody to heal.
    /// </summary>
    public interface IMapParty
    {
        /// <summary>One line for the top of the map, e.g. "Mage 32/50".</summary>
        string StatusLine { get; }

        /// <summary>Heal everyone still standing by a fraction of their max health. Returns a line describing it.</summary>
        string Rest(float fraction);
    }
}
