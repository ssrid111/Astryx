# Level 4: Repair the Distress Beacon

Open Assets/Scenes/Level4.unity in Unity 6000.5.10f1, or finish Level 3 and choose Continue to Level 4. The main menu also offers Levels 3 and 4 for presentation access.

1. Enter the room. Open Signal Filters from the HUD, or approach the left station and press E.
2. Toggle Bands A and C on; leave B off. The overlapping ring and diamond disappear, leaving the star. Collect Frequency Crystal.
3. Open Inventory (I) to see the real crystal item in the six-slot grid. Open the right beacon station and insert the crystal; the backend consumes that item once.
4. Move the dial to 64 MHz (62–66 is accepted). The dashed mint and solid purple waves align. Transmit the distress call to complete the mission and open the door.
5. Finish returns to the main menu, or return to the room and approach the open door with E.

This is a short presentation sequence with no time limit or survival drain. Closed popups preserve progress. Inventory opened from either puzzle returns to that puzzle. Escape closes popups or opens pause. Restart Level asks for confirmation and reloads the entire Level 4 scene, including both puzzles and inventory. Progress is session-only; this does not extend the shared save format.

The UI uses a UIDocument with the shared Assets/Scripts/Runtime/Astryx.uxml shell, Astryx.uss panel/button/type theme, and Assets/Settings/AstryxPanelSettings.asset. Level4.uxml defines the level-specific contents; GameplayHUD.uxml, GameplayTheme.uss, and InventoryTiles are shared across all four levels. Level4.uss adds only the signal and waveform layout. There is no active Level 4 Canvas UI. The inherited Canvas is disabled in this clone. The waveform is drawn as UI Toolkit vector content, with a dashed player signal so the difference is visible without color.

The room is cloned from current Level1; the source scene, Level3 scene, wall puzzle, audio assets, and shared inventory backend remain unchanged. Inherited repair/survival/enemy/UI scripts and old audio sources are disabled only in the new Level4 clone. Existing ship art, pattern icons, and audio clips are reused. Level3Objective changes only the mission-completion button destination and label; the existing wall riddle and hatch progression remain intact. A namespaced scene constant and enabled build-list entry make the transition work after merge without running a setup tool.

Audio is disabled by request. Level 4 creates no ambient/effect sources and its controller plays no clips. The shared gameplay bootstrap also stops and mutes inherited sources. Existing audio files remain untouched.

Editor builder: Tools > Astryx > Level 4 > Create Distress Beacon Room creates a new scene only and refuses to replace an existing Level4 scene.

DistressBeaconTests covers all filter combinations, ordered progression, single crystal reward, invalid input, tuning tolerance boundaries, clamping, and one-time completion. Runtime validation additionally covers actual backend inventory, full/locked slots, modal movement, restart, assigned audio, menu entry, and the Level 3 completion transition.

UI Toolkit validation: 15 puzzle-rule cases and one saved-scene regression passed, plus 60 runtime checks using actual Toolkit NavigationSubmit, SliderInt changes, and I key events. Reviewed 1600x900 and 1200x1000 screenshots. The shared shell, stylesheet, and Panel Settings assets are referenced unchanged.
