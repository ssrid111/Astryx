# Level 4 and Level 5 audio

Audio is assigned in the saved `Level4`, `Level4 Distress Beacon`, `Level5`, and `Level5 Reactor Escape` scenes. The enabled game flow uses the Distress Beacon and Reactor Escape variants. Each scene has a preplaced **Level Audio (Scene Objects)** root; no audio sources are constructed at runtime.

| Uploaded audio | Trigger |
| --- | --- |
| Start The Chaos.mp3 | Quiet looping background music; softer during menus and low oxygen; stops on failure/completion. |
| _You died_ - deep monster voice.mp3 | Actual oxygen failure, once per failure. |
| metallic-screaching-ambience-locran-1-01-01.mp3 | Low-volume blob ambience while its threat indicator is active. |
| mixkit-sci-fi-warp-slide-3113.wav | Next Level transition, with a short outgoing cue before loading. |
| mixkit-sci-fi-high-tech-sounds-860.wav | Quiet analyzer ambience while Level 4 Station 1 is open. |
| mixkit-sci-fi-gear-turn-885.wav | Fate Roulette spin and Level 5 mirror rotation. |
| mixkit-water-sci-fi-bleep-902.wav | Manual oxygen-canister use; Level 4 frequency alignment. |
| mixkit-sci-fi-radio-waves-895.wav | Radio loop while Level 4 Station 2 is open. |
| mixkit-apocalyptic-stomp-impact-3057.wav | Level 5 reactor surge. |
| mixkit-sci-fi-interface-robot-click-901.wav | UI buttons, inventory inspection/pickup, and crystal collection. |
| mixkit-sci-fi-cinematic-melodic-horror-transition-897.wav | First three seconds as a blob-arrival cue; never played as a full 25-second overlapping effect. |
| mixkit-fast-sweeping-transition-164.wav | Popup/menu changes. |
| mixkit-intro-text-glitch-2950.wav | Harmful Fate result and an empty airlock vent. |
| mixkit-dark-synth-oscillator-646.wav | Quiet tension bed during critical oxygen. |
| mixkit-sci-fi-positive-notification-266.wav | Helpful Fate result and a cleared Level 4 signal. |
| mixkit-futuristic-sweep-pass-by-169.wav | Reactor shift and mission completion. |
| mixkit-sci-fi-plasma-gun-power-1680.wav | Level 4 transmission and Level 5 fully charged pod. |
| mixkit-spaceship-engines-slow-down-2737.wav | Airlock ejection and escape-pod launch. |
| mixkit-machine-activation-short-3180.wav | Installing the Level 4 crystal. |
| mixkit-laser-weapon-shot-1681.wav | Laser activation/resume and reactor-side change, with a cooldown. |
| mixkit-sci-fi-robot-speaking-289.wav | Mission-brief announcement. |
| mixkit-industrial-metal-sliding-door-200.wav | Exit/pod door opening and airlock hatch opening. |
| mixkit-scanning-sci-fi-alarm-905.wav | Low oxygen or impending Level 5 meltdown. Oxygen takes priority so both alarms do not play together. |

## Playback behavior

- Oxygen canisters remain manual inventory actions.
- Long alarm clips loop on their own channel rather than restarting every frame or every three seconds.
- Menus stop danger/ambient loops; music remains quieter in menus. Station ambience is allowed only inside the corresponding puzzle popup and stops when it closes.
- UI clicks, mirror turns, laser shots, signal success and frequency alignment are throttled to prevent overlapping copies during rapid input.
- Every new audio reference is optional in the existing scripts. The same setup now extends to the menu and active Levels 1–3; see `WHOLE_GAME_USAGE.md`. The shared gameplay UI prefab is retained.
- The original Rahaf WAV files remain in the repository. No existing audio bytes were edited or deleted.
- The menu's master volume continues to control all channels through `AudioListener.volume`.
