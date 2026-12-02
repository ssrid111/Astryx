# Shared Astryx gameplay UI

All four gameplay levels use the existing `Astryx.uxml` shell, `Astryx.uss` palette/panels/buttons, `AstryxPanelSettings`, and uploaded item/pattern artwork.

- `GameplayHUD.uxml` supplies the same three-panel status/objective/effect header and inventory/action dock everywhere. Level 4 shows beacon status instead of inventing oxygen mechanics.
- `GameplayTheme.uss` supplies shared modal typography, spacing, buttons, and uniform three-column inventory tiles. Level-specific puzzles add only their necessary content.
- `InventoryTiles` reads real backend slots, including locked/bonus slots. Levels 1 and 3 retain their separate repair-cable slot; Levels 2 and 4 do not gain a phantom cable slot. The full grid scrolls; quick slots show the first six entries.
- `SharedGameplayBootstrap` attaches Toolkit presentation to Levels 1–3 at runtime and hides the old Canvas rendering without resaving teammates' scenes or changing their shared prefab. Existing controllers continue to own progression, survival, Fate Roulette, pickup, save/load, and puzzle rules.
- Small partial presentation APIs expose state and delegate menus. Legacy UI keyboard processing is skipped while Toolkit owns input. World interaction scripts and player movement pause behind menus; hidden native Selectables do not also receive Enter.
- Canister use calls the existing Fate backend. Full oxygen and locked slots do not discard items. Level 2 cards call the existing memory-game controller.
- Pause, full-level restart confirmation, inventory, brief, completion, and failure use shared styles. Save/load stays delegated to existing Level 1/3 systems; Levels 2/4 do not advertise unsupported saves.
- Level 4 uses its own two-puzzle controller with the same HUD, styles and inventory renderer.

Gameplay is silent by request: existing scene AudioSources are stopped and muted when gameplay loads, and Level 4 has no music or effect source. Audio files and teammates' sound logic are preserved, and saved master-volume preferences are not changed.

`Assets/Resources/AstryxGameplayUI.asset` packages the shared shell/layout/Panel Settings references for runtime loading. The editor command Tools > Astryx > Shared UI > Update Toolkit Asset References refreshes those references; it is not required after pulling because the asset is committed.

Validation: three shared UI asset/inventory tests and 113 runtime checks passed across all four levels, including original canister use, lock and bonus slots, modal movement/interaction gating, threat display, one-spin rules, matching, wall-riddle/hatch behavior, the beacon, restart, silent audio, and the full 1 > 2 > 3 > 4 > menu route. Screenshots were reviewed at 1600x900 and for a 1200x1000 inventory. The Level 1/3 final repair/door states were restored through existing APIs for the transition checks. Save/load actions remain delegated; the audit did not write save files.
