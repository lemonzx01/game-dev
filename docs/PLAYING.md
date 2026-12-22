# Playing Fantasy World Simulator (prototype)

## Start
- Double-click `Play.cmd` in the repository root (or run it in a terminal). It builds the C# projects, imports assets the first time, and opens the game with the Godot 4.7.2 .NET installed by Scoop (`scoop install godot-mono`; .NET SDK 10.0.404 per `global.json`).
- **Standalone build:** `build/windows/FantasyWorldSimulator.exe` (with `FantasyWorldSimulator.pck` and `data_Game_windows_x86_64/`, ~182 MB, self-contained .NET runtime; copy the whole folder). Rebuild it with:
  ```powershell
  & "$env:USERPROFILE\scoop\apps\godot-mono\current\godot-mono.console.exe" --headless --path Game --export-release "Windows Desktop" ../build/windows/FantasyWorldSimulator.exe
  ```
  This needs the Godot 4.7.2 .NET export templates in `%USERPROFILE%\scoop\apps\godot-mono\current\editor_data\export_templates\4.7.2.stable.mono` (installed 2026-11-24 from the official `Godot_v4.7.2-stable_mono_export_templates.tpz`, SHA-512 verified) and `Game/Game.sln` (the .NET exporter requires a solution). `build/` is git-ignored.

## What you see
A 128×128 pixel-art world generated from seed 1 (placeholder art, `Assets/CREDITS.md`) with 120 animals and two towns: Ashford (humans, blue tunics) and Cinderhold (demons, red skin and horns). The camera starts close to Ashford; zoom out with the mouse wheel. Day and night follow the simulation clock. They eat, drink, rest, flee, hunt, breed, age and die on their own; seasons change the plants. The top line shows year, season, day, clock and weather (F3 adds the tick).

## Controls
Speed, God powers, save and load are also buttons at the bottom left. Point at a house or tree to see through it. Cards under the town panel report big events; click one to go there and follow who it is about (F, Esc or the arrow keys let go). In God mode a left click places instead of selecting.

| Key / mouse | Action |
|---|---|
| Arrow keys, mouse wheel | Pan, zoom |
| Space | Pause / resume |
| `.` | One tick while paused |
| 1 / 2 / 3 / 4 | Speed ×1 / ×2 / ×4 / ×8 |
| Left click (outside God mode) | Select the animal under the cursor (inspector: vitals, action, personality, fear, memories, bonds; dead animals keep their history) |
| F | Follow the selected animal |
| Esc | Clear selection |
| F3 | Show/hide technical details (tick, entities, event cursor, backlog) |
| G | God mode on/off |
| Q / W / E (God mode) | Spawn tool / terrain brush / town tool |
| Tab (God mode) | Next species / terrain / people |
| Left or right click (God mode) | Spawn or paint on that tile (the world can refuse, e.g. painting a mountain on an animal) |
| F5 / F9 | Quick save / quick load (`%APPDATA%\Godot\app_userdata\Fantasy World Simulator\saves\quicksave.fws`) |

The bottom-right feed lists births, deaths (with cause and killer), attacks, shots, spells, tamings, your God actions and save/load results.

## What people and animals can do (T015–T019)
- Towns farm, gather, store, trade with coins and keep guards (one per 8 members). Idle townsfolk read the town book; finishing it makes them casters with mana (Firebolt at range, Heal for wounded townmates).
- **Playing a creature:** click it, press P. WASD walks, E eats or drinks, R attacks, V shoots (ranged guard with a bow or crossbow), T casts Firebolt, H heals, Y feeds an animal, Z rests, X leaves. The nearest valid target is chosen for you. Its body still gets hungry, hurt and can die. To play the dragon: G, Tab until Dragon, right-click to place it, G again, click it, P.
- A fever can start from a bad wound, a rotting carcass or a town outbreak, and spreads to others of the same kind nearby. The inspector shows เป็นไข้ (ill) or มีภูมิคุ้มกันไข้ (immune), the event feed reports fever and recovery, and Heal shortens it. Wolves and the dragon never catch it.
- Villagers flee danger, but cornered or brave ones with friends nearby fight back. Damage depends on skill, health, allies and the target's toughness.
- Idle townsfolk may feed nearby deer, rabbits or wolves from town food; the animal can refuse. With enough trust it is tamed by the town, stays nearby and is not treated as a threat.
- **Dragon** (God spawn only: G, Q, Tab until Dragon): armoured, eats large game, everyone fears it, and it turns on whoever hurts it.
- Effects show real events: fireball and impact for Firebolt, green light for Heal, impacts for hits.

Playtest checklist: `docs/PLAYTEST.md`. Known issues: `docs/KNOWN_ISSUES.md`.
