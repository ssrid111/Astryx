# Level 2 — matching puzzle and room

The main game uses `Swetha Scene Level 2`. Level 1's Next Level button and the main menu's Level 2 selection load this scene.

## Play

Choose **Start Mission** on the shared mission brief to open the 12-card puzzle. Match all six pairs. **Back to Room** closes the popup without losing matches or revealed cards; WASD movement resumes. To reopen it, approach the terminal on the upper-right wall and press **E**. Interaction measures reach from the player's collider rather than its center, so the terminal remains reachable beside the wall.

Pause and inventory popups freeze the matching clock and mismatch reveal delay. Player movement stops while the cards or another popup are open. Completing six pairs opens the result screen; **Next Level** continues to Level 3. Restart reshuffles the cards. Puzzle progress is kept only for the current scene session.

## Shared systems

Level 2 reuses `AstryxGameplayUI.prefab` for the mission brief, inventory bar, oxygen meter, Fate Roulette and menus. The existing `InventorySystem` stores picked-up oxygen canisters; selecting a canister opens its use confirmation. Fate Roulette still uses the existing outcome controller.

The matching board and its cards are saved as editable Canvas objects in the scene. `SwethaLevel2UI` controls their visibility and connects the card buttons to `MemoryMatchGame`; it does not create the board at runtime.

## Repair-table variant

The separate `Level2 Repair Table` scene keeps the team's exploration-first design: after Start Mission, approach the table on the left and press **E**. This variant is not currently the Level 1 destination. Its collider-based table interaction is preserved by the entry fix.

The legacy scene builders under `Editor` are authoring tools. Opening the saved scenes does not require running them; rebuilding a scene intentionally can replace scene edits.
