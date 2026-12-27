# Map

A branching map where forks are decided by dice. Open `Scenes/MapPrototype.unity` and press Play.

- **Change the map:** edit `Data/Act1.asset`. Mistakes (dead ends, unreachable paths) show as console warnings.
- **Add a traversal die:** Create > Scriptable Objects > TraversalDice, then add it to the lists on `MapCanvas`.
- **Main menu:** add the planned persistent GameManager and EventManager GameObject, and connect the
  Start button's OnClick to `StartGameBtn.StartGame`. The current combat controller is named
  `CombatManager` and must remain in the combat scene, not on the persistent object. `EventManager`
  persists its entire GameObject. All three scenes are enabled in Build Settings.
- **Combat:** `MapCombatCoordinator` is added to the map controller at runtime. It accepts supported
  requests, keeps the map loaded while the combat scene is additive, and returns after the result is
  confirmed. `CombatResultScreen` already has its handler and win/lose text assigned. Add a UI Button
  under that screen and set its On Click target to `CombatResultScreen` → `CombatResultHandler.ConfirmResult`.
  Without this button the result cannot be dismissed. If nobody accepts a request, or a transition fails,
  the stand-in screen remains available.
- **Prototype party:** edit `Party Characters` on `MapCanvas`; each entry supplies a combat slot.
  Each run owns its own health, which survives combat and can be restored at rest nodes; character
  assets are not modified. Restarting creates a fresh party. The combat scene currently uses the
  Mage asset as a placeholder for all three enemies: replace those scene prefab overrides with the
  desired enemy characters. All combat statuses are cleared when combat ends.
- **Tests:** `DungeonDice.MapTests` (Edit Mode) and `DungeonDice.MapPlayModeTests` (Play Mode) in the Test Runner.

Changes outside this folder: `TraversalDice.cs`, a traversal case in `DiceHandler` and `DiceManager`, two event
names, and the scene's entry in Build Settings. Icons are from Kenney (CC0).
