# Character select

A pick-your-party screen in front of the map. Open `Assets/Map/Scenes/MapPrototype.unity` and press Play.

- **`BaseCharacters` stays the source of truth.** A `CharacterCard` only adds a name, text and art around it.
- **Character only on paper?** Leave the card's Character field empty and fill in Written Skills. It shows as
  "IN DESIGN" and can't be picked. Link the asset later and it becomes playable, with no code changes.
- **Add a card:** Create > Scriptable Objects > Character Card, then add it to Roster on `MapCanvas`.
- **Skip the screen:** empty the Roster list.
- **Use the party in combat:** add `CombatPartyLoader` to PlayerTeam. When a fight ends, call
  `CombatPartyLoader.SaveHealth(RunParty.Current)` before leaving the scene.
- **Tests:** `DungeonDice.CharacterSelectTests` (Edit Mode).

Changes outside this folder: `UnitController.SetCharacter` (new method), and the map controller starts on this screen.
