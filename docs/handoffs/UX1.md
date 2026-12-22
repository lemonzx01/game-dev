# UX1 — A readable opening: morning start, names, plain-language panels

- **Agent:** Claude Code | **Status:** REVIEW | **Date:** 2026-12-22
- **Branch:** `feat/UX1-opening-names` (worktree `worktrees/UX1-claude`), from `feat/ISO-isometric` ca2c15e with main 66244f4 merged in
- **Files:** `Game/` only; `Simulation/` and `Tests/` are identical to main

## Changes
- `SimulationBridge.WarmUpTicks` (700 in `Main.tscn`): the opening lives through ordinary ticks before the first frame, so
  the game opens at 07:00 with people at work. Its events are skipped by the feed and effects. Off with `StarterAnimals = 0`.
- `Names.cs` (new): a person's name from world seed, id, people and sex. Not stored; the same after save and load.
- `InspectorPanel`, `EventFeed`: Thai, names for ids, words for needs and traits, clock time for ticks; finished houses are
  reported; a line identical to the last one is not repeated.
- `MapRenderer`: people awake show through houses and trees, with names from zoom 2 up; creatures sharing a cell stand
  side by side in seven places (`Slots`; owner saw two sheep drawn as one); labels are drawn at screen size; the opening zoom is 2 (was 3).

## Verification
- `dotnet run` in `Tests/Simulation.Tests`: 268/268 groups. Game build: 0 warnings.
- All 7 Godot acceptances pass on the final code. `MoodAcceptance` sets `WarmUpTicks = 0`, because it starts with the night;
  text checks follow the new wording; `SettlementAcceptance` also checks the morning start, names and the house line.
- Seen in recorded frames (07:00-09:00, day 1). NOT RUN: a person playing it, later days, frame time with many people.

## Open
- The top bar, town panel, God tools, save and possession messages are still English.
- A town's name can cover the names of people near its centre.
- Names repeat in a large town (96 per people and sex).

## Next step
- Independent review, then the owner plays it (`Play.cmd` in this worktree) and decides on merging.
