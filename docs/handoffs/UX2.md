# UX2 — Alerts to follow, on-screen controls, walking on the ground, see-through buildings

- **Agent:** Claude Code | **Status:** REVIEW | **Date:** 2026-12-22
- **Branch:** `feat/UX2-follow-events`, stacked on `feat/UX1-opening-names` 1629bf3 (that head is under Antigravity's review)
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

## Verification
- Game build 0 warnings; all 7 Godot acceptances pass on the final code, with new checks for the buttons, alerts, follow
  and thinning. Simulation.Tests 268/268 was run on UX1; nothing it covers has changed since.
- Seen in recorded frames: hover, God mode, following, two wolves placed by clicks and the alert they raised.
- NOT RUN: a person playing it, long runs, frame time.

## Open
- At x1 a person crosses a 6 m cell in 0.2 s, so walking still looks hurried. That is `TicksPerSecond` = 10 (host pace);
  halving it would calm the walk and double the length of a day. Owner decision.
- Scenery in the zoomed-out baked layer does not thin.

## Next step
- Owner plays it; review after UX1's is in.
