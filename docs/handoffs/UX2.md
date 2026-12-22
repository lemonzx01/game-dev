# UX2 — Alerts to follow, on-screen controls, walking on the ground, see-through buildings

- **Agent:** Claude Code | **Status:** DONE (merged to main 2026-12-22, 8f6d9dc) | **Date:** 2026-12-22
- **Branch:** `feat/UX2-follow-events`, stacked on `feat/UX1-opening-names` 1629bf3
- **Files:** `Game/` and docs only; `Simulation/` and `Tests/` are identical to main

## Changes
- `AlertsPanel.cs` (new): cards for danger at a town, people's births, deaths and fevers, tamings, moves, new and ruined
  towns. A click selects, follows and zooms in (`ObserverController.GoTo`). One card per kind and place.
- `Hotbar.cs` (new): buttons for pause, speed, God powers, save and load. In God mode a left click places, as the right does.
- All remaining on-screen text is Thai. New towns get names (`Emberfall`) instead of "Demon town 1".
- Owner: "why do people float about". Creatures had no ground shadow; they dashed across a cell and waited; UX1's
  see-through copies stood on roofs; the follow camera jumped by cells. Now: a shadow, a steady pace from
  `MoveTicksPerTile`, no copies, and the camera follows the drawn feet.
- Owner: point at a house or tree to see behind it. It thins under the mouse, or in front of the selected creature.
- Fix of a UX1 bug: `TradePaid.Target` is the selling town, and the feed named it as a person.

## Reviews closed here
- **Antigravity on UX1** (`review/UX1-antigravity` 334bf0a, CHANGES REQUESTED, 13 findings): 1, 5 (parts 1, 2) and 10 were
  already fixed by UX2; the rest are fixed in e1fd8bd.
- **Four reviewers with refuters on e1fd8bd**: 34 of 40 findings held (some are the same). **Three more on those fixes**: 13
  of 14 held (one twice). **Two on the last small fixes**: 3 of 3 held. All that held are fixed. The larger ones:
  - God mode: a click on a panel or between buttons placed something in the world behind it. Beside a short row it still places.
  - Alert cards start below the town list, wait while paused or under the mouse, and a town's danger card lasts as long as a
    living, untamed threat is there. Calm news never replaces danger.
  - Walk frames were lost at x4 and x8. Sleepers lay across the front of their house; they now walk in, then lie behind the wall,
    side by side.
  - Two towns founded while paused got the same name, also across a save and load.
  - Arrow keys let go of a followed creature; choosing a speed resumes; loading without a save says so in Thai.
- The six remarks on names and wording that were rejected are matters of taste; most of those names were changed anyway.

## Verification
- Game build 0 warnings. All 7 Godot acceptances pass on the final code. Simulation.Tests 268/268; `Simulation/` and
  `Tests/` do not differ from main.
- The new checks were tried against the old bugs, put back one at a time in a scratch copy: 43 of 43 caught. Four checks had
  missed theirs at first and were made stronger. Not covered by a check, seen in pictures only: the town name and people's
  names at each zoom, the shadow's size, a house staying solid behind a button.
- Frame time, 180 people in one town, real window, no VSync: zoom 2-3 was 19-24 ms before e1fd8bd, 5.0-7.5 ms now (x1 to x8).
- A sleeper on a full cell stood up when another place fell free. No check covers it; tried in a scratch scene with 14
  homeless people for 5 days on seeds 1-4: 12 times before the fix (all on seed 2), none after.
- Recorded frames viewed: opening, five towns with a danger card, zoom 4, zoomed out and back in, bedtime, night, two people asleep in one house.
- NOT RUN: a person playing it, long runs, a screen other than 1152x648.

## Open
- At x1 a person crosses a 6 m cell in 0.2 s, so walking still looks hurried. That is `TicksPerSecond` = 10 (host pace);
  halving it would calm the walk and double the length of a day. Owner decision.
- Scenery in the zoomed-out baked layer does not thin.
- A load reads the save twice, to learn which towns are about to be founded.

## Next step
- The owner plays it on main. Open points above are P6 and P7 in docs/KNOWN_ISSUES.md.
