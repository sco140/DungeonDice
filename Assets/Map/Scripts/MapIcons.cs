using UnityEngine;

namespace DungeonDice.Map
{
    /// <summary>The map's icons in one asset, so art can be swapped in one place. Empty slots are fine: the map shows text.</summary>
    [CreateAssetMenu(fileName = "MapIcons", menuName = "Scriptable Objects/Map/Map Icons")]
    public class MapIcons : ScriptableObject
    {
        public Sprite nodeStart;
        public Sprite nodeCombat;
        public Sprite nodeElite;
        public Sprite nodeRest;
        public Sprite nodeTreasure;
        public Sprite nodeBoss;
        public Sprite die;

        public Sprite ForNode(NodeType type) => type switch
        {
            NodeType.Start => nodeStart,
            NodeType.Combat => nodeCombat,
            NodeType.Elite => nodeElite,
            NodeType.Rest => nodeRest,
            NodeType.Treasure => nodeTreasure,
            NodeType.Boss => nodeBoss,
            _ => null,
        };
    }
}
