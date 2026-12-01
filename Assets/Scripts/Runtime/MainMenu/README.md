# Astryx main menu

Matches the existing cream / blue / purple Astryx UI and reuses the astronaut, star and blob illustrations. The layout is editable UXML; colors, spacing, buttons and decorations are USS. C# connects the controls. Designed for landscape 16:9 at 1600 × 900, scaling to 1920 × 1080 and 1280 × 720 through Panel Settings.

## Open the clickable preview

1. Open the Astryx repository project in Unity and let scripts finish compiling.
2. Choose **Tools → Astryx → Main Menu → Open Interactive Preview**.
3. Enlarge the preview window. Click How to play, Settings, Credits and Quit; Back or Escape returns to the menu. Tab navigates and Enter selects a focused button.
4. Start Mission displays a preview message here. The volume slider updates its percentage in the preview; it changes actual master volume only in the runtime scene. Previewing does not change the open scene or the game's sound.

## Create a playable menu scene

1. Stop Play Mode. Choose **Tools → Astryx → Main Menu → Create Separate Menu Scene**.
2. Save any current scene changes if prompted. Choose a NEW path, for example `Assets/Scenes/AstryxMainMenu.unity`. This command does not replace existing scenes.
3. The tool creates a separate menu scene, camera, UIDocument, controller, and its own Panel Settings. It leaves gameplay scenes and Build Profiles untouched.
4. In the active **File → Build Profiles → Scene List**, add the new menu scene first and keep `DemoRoom` enabled after it. The existing room is not edited.
5. Press Play in the menu scene. **Start Mission** loads `DemoRoom`. If that scene is missing from the active scene list, the menu shows a recoverable message.

Alternatively, create your own menu scene, add a UIDocument with `AstryxMainMenu.uxml`, assign a Panel Settings asset with Scale With Screen Size / 1600 × 900 / Match 0.5, and add `AstryxMainMenu` to the same object.

## Teammate integration

- `AstryxMainMenu` has a `Gameplay Scene` field defaulting to `DemoRoom`.
- To use an existing team scene loader, disable **Use Built In Scene Loader** and wire **Start Mission Requested** to its public start method. The built-in loader and event route are alternatives; only the selected route runs.
- Start Mission loads the configured gameplay scene. A Continue flow is not connected; the existing gameplay systems own save/load.
- Settings are deliberately small: master volume and reduced menu motion, applied for the current session. They do not write saves or PlayerPrefs. This does not introduce music or sound assets.
- Quit asks for confirmation. In the Unity editor it displays a message; in a desktop build it exits; in WebGL it tells the player to close the tab.
- Back restores focus to the button that opened the popup. Gameplay menu buttons are disabled while a popup is open.
- Change credits text in the UXML when the team confirms final attribution.

## Files and boundaries

- `AstryxMainMenu.uxml` — home, how-to-play, settings, credits, quit confirmation.
- `AstryxMainMenu.uss` — scoped visual styles; does not restyle the existing HUD.
- `AstryxMainMenuView.cs` — popup navigation, focus, slider display and gentle astronaut motion.
- `AstryxMainMenu.cs` — UIDocument host, volume, scene-load delegation, Escape and quit.
- `Editor/AstryxMainMenuPreview.cs` — interactive editor preview and separate-scene setup.

Only this new UI directory and its metadata are added for the main menu. Earlier local HUD work remains separate. No teammate backend script, existing scene, save format, package, or build setting is modified.

The review ZIP includes these files and unchanged shared artwork dependencies at their original `Assets/Sprites` paths. Extract into a review copy of the project first. The menu itself does not require the Input System package; it handles Back through UI Toolkit keyboard and navigation events.
