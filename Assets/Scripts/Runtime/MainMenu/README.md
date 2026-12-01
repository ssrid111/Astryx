# Astryx whole-game main menu

Open Assets/Scenes/Astryx Main Menu.unity and press Play using Unity 6000.5.10f1.

- Start Game loads AlyssaScene (Level 1). It does not erase the team's saved progress.
- Level Select offers Level 1 and Swetha Scene Level 2. Level 2 starts in the explorable room; its matching puzzle opens at the terminal.
- How to Play explains both missions and their controls.
- Settings saves master volume and reduced menu motion on this device using namespaced PlayerPrefs. No gameplay saves are modified. The menu adds no music or sound files.
- Credits uses Astryx Team.
- Quit asks for confirmation; in the editor it explains that quitting is available in a standalone build.

The menu uses the game's existing space background and player artwork, with mint console accents. It supports keyboard focus, Escape/Back, scrollable popup content, and a simplified single-column layout for narrow windows. Missing scenes show an error players can recover from; duplicate scene-load requests are ignored.

The ready-made build scene list starts with Astryx Main Menu, then AlyssaScene, then Swetha Scene Level 2. Original teammate scenes and backend files are unchanged. Existing AstryxSceneFlow runtime navigation connects Level 1 to the menu and Level 2.

Tools > Astryx > Main Menu > Open Interactive Preview opens a presentation preview; its mission buttons display messages. Use the saved scene for actual gameplay.
