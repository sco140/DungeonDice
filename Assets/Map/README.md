# Map

A branching map where forks are decided by dice. Open `Scenes/MapPrototype.unity` and press Play.

- **Change the map:** edit `Data/Act1.asset`. Mistakes (dead ends, unreachable paths) show as console warnings.
- **Add a traversal die:** Create > Scriptable Objects > TraversalDice, then add it to the lists on `MapCanvas`.
- **Connect combat:** listen for `EventNames.MapCombatRequested`, call `request.Accept()`, and call
  `MapRunController.Instance.ReportCombatResult(won)` when the fight ends. Until then a stand-in screen asks who won.
- **Connect the party:** implement `IMapParty` and pass it to `MapRunController.SetParty`.
- **Tests:** `DungeonDice.MapTests` (Edit Mode) and `DungeonDice.MapPlayModeTests` (Play Mode) in the Test Runner.

Changes outside this folder: `TraversalDice.cs`, a traversal case in `DiceHandler` and `DiceManager`, two event
names, and the scene's entry in Build Settings. Icons are from Kenney (CC0).
