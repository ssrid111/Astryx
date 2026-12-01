# Level 2 — room, inventory grid, and matching popup

Only Swetha Scene Level 2 is changed in this revision. AlyssaScene and the team's Level 1/backend source remain unchanged. The proposed Level 1 circuit-repair/door work was cancelled and has not been implemented.

## Play

Open Assets/Scenes/Astryx Main Menu.unity, press Play, and choose Level 02. Enter the room from the brief. Use WASD to explore, E to pick up a nearby canister, I (or Inventory / I) to open the inventory, and Pattern Terminal to open the 12-card matching puzzle. E also opens the terminal when standing near it.

The original AlyssaScene still has its own Level 1 inventory UI. Select **Swetha Scene Level 2** to review the new inventory.

## Inventory

The roomy quick bar and full grid read the same existing InventorySystem. Level 2 starts with six real empty slots; there is no extra placeholder repair-cable row. Picked-up items display an icon and their actual name. Empty/locked slots remain visible. Selecting a tile opens its full details without using or discarding it.

The grid has three columns, scrolling for additional backend slots, and a scrollbar/scroll hint when needed. The quick bar summarizes the first six slots and indicates additional capacity in the grid. Unknown item names get a generic item icon while keeping their full actual name in the detail panel.

Level2RoomPickup stores the room's canister through InventorySystem.AddItem. A full inventory leaves the pickup in the world. This adapter belongs only to Level 2; the original pickup scripts are unchanged. Item-use/survival mechanics are not added by this inventory display.

## Room and puzzle

This remains a clone of the latest Alyssa room (base afe6e9d0ef9c55f7dd5c90f5895fb5bbb28634ec). It retains the room art, player, collisions, native Canvas, font, EventSystem, and prefab links. Player movement and the inventory backend are enabled in the clone. Inherited Level 1 repair, exit, save, alien and survival behaviours remain inactive only in this Level 2 scene; the Level 1 circuit pickup is hidden here.

The matching puzzle opens in a popup and keeps progress when closed. Its clock advances only while playing the puzzle. Inventory, room exploration, and pause freeze the puzzle clock and mismatch delay. Movement and world pickups stop while a popup is open. No global Time.timeScale changes are used.

The six-pair shuffle, move count, locked matches, delayed mismatches, restart confirmation and completion work as before. Completing the puzzle offers Back to Room, Play Again, and Main Menu. Current room inventory and puzzle progress live only for this session; there is no Level 2 save/continue feature.

The Canvas uses Expand scaling, top-anchored headers, and a bottom-anchored quick inventory to keep slots readable in a narrow/tall Unity Game view as well as 16:9.

## Files

- SwethaLevel2UI.cs: room/popup states, movement gating, keyboard shortcuts and matching UI.
- MemoryMatchGame.cs: independent matching rules (12 NUnit cases under Editor/Tests).
- Level2InventoryGrid.cs: live grid, quick-slot data and item details.
- InventorySlotView.cs: item icon, name, empty/locked/selected presentation.
- Level2RoomPickup.cs: Level 2 inventory pickup adapter.
- Editor/SwethaLevel2Builder.cs: creates the scene; Upgrade Room and Inventory rebuilds this owned Level 2 scene while preserving its GUID. Back up your own Level 2 scene edits before intentionally rebuilding it.

All UI objects are native editable Canvas components. The new inventory icons are copied from existing project art under Assets/Sprites/UI/Level2/Inventory, preserving the shared source assets and metadata.
