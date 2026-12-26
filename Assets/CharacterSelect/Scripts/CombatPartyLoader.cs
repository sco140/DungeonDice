using UnityEngine;

namespace DungeonDice.Characters
{
    /// <summary>
    /// Puts the chosen party into a combat scene. Add it to the PlayerTeam object. It runs before
    /// GameManager.Start, so the first roll already uses the chosen characters' dice. With no party
    /// (for example when SampleScene is played on its own) it does nothing, and the characters set in
    /// the Inspector are used as before.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class CombatPartyLoader : MonoBehaviour
    {
        private void Start()
        {
            if (RunParty.Current != null) LoadParty(RunParty.Current);
        }

        public static void LoadParty(RunParty party)
        {
            var units = PlayerTeamManager.Instance.GetTeam();
            for (int i = 0; i < units.Length && i < party.Members.Count; i++)
            {
                if (units[i] != null) units[i].SetCharacter(party.Members[i].Character, party.Members[i].CurrentHealth);
            }
        }

        /// <summary>Call when a fight ends, before leaving the combat scene, so damage carries over to the map.</summary>
        public static void SaveHealth(RunParty party)
        {
            var units = PlayerTeamManager.Instance.GetTeam();
            for (int i = 0; i < units.Length && i < party.Members.Count; i++)
            {
                if (units[i] != null) party.Members[i].SetHealth(units[i].Health);
            }
        }
    }
}
