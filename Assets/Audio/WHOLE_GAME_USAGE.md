# Whole-game audio

The enabled game flow is:

Astryx Main Menu → Level1 → Level2 Repair Table → Level3 Navigation Log → Level4 Distress Beacon → Level5 Reactor Escape.

Each scene has preplaced audio sources under `Level Audio (Scene Objects)`. No audio manager, source, or UI object is created at runtime. The existing shared gameplay UI prefab is retained.

- **Main menu:** background music, button clicks, page transitions, launch cue and master-volume control.
- **Level 1:** background music, cable/canister pickups, manual canister use, power repair, exit opening, Fate Roulette, blob, low oxygen, failure and completion.
- **Level 2:** the existing Level 2 controller delegates common audio to its disabled shared `AstryxUI` component. Card clicks, match/mismatch, power-cell repair, door opening, inventory, Roulette, danger and failure sounds are wired without enabling a second UI controller.
- **Level 3:** correct/wrong wall inputs, solved machinery, reading-panel/menu changes, door opening and the same shared room sounds.
- **Levels 4–5:** the existing beacon/reactor integration remains in place. See `LEVEL4_LEVEL5_USAGE.md` for the uploaded-file mapping.

`Start The Chaos.mp3` is the background track. Its playback position is remembered between scene transitions and restored by the next scene's preplaced music source. Menu and low-oxygen states lower its volume. Completion/failure stops the active scene loop; returning to the menu resumes the stored position. The menu's master-volume setting controls all audio.

Long one-shot effects have cooldowns, and warning/ambience loops stop during relevant pause states. The uploaded `You died` voice is used for failure. Oxygen canisters remain manual inventory actions.

No existing music or sound recordings were deleted or edited. Only the enabled game scenes are extended here; unused legacy Level 2/3 copies retain their existing scene setup.

## Verification

Unity 6000.5.10f1: all 69 EditMode tests passed after the changes. Temporary runtime QA checked 41 whole-game audio behaviors and 52 Level 4/5 regression behaviors, including scene transitions, clip bindings, UI feedback, inventory use, puzzle sounds, loop cleanup and repeat-play guards. Exit completion was simulated with the existing scene state APIs. No temporary QA or scene-authoring scripts are included in the commit.

Physical listening, natural clip completion and final volume balance still need a check on a machine with working audio: this execution environment does not advance the audio DSP clock.
