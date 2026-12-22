# ISO2 — The remaining drawn art, at true size

- **Agent:** Claude Code | **Status:** MERGED (2026-12-23, 6617e6f) | **Date:** 2026-12-22
- **Branch:** `feat/ISO2-true-size-art` from main 9a48e38
- **Files:** `Game/`, `tools/art/` and docs only; `Simulation/` and `Tests/` are identical to main

## Changes
- **Scale.** One art pixel is 1/34 m: a person 58, a cell 204 x 102. World units stay 64 x 32 per cell (A018), so picking,
  camera and effects needed no change. The art is one screen pixel per drawn pixel at zoom 3.19; the view opens at 2.25.
- **Creatures.** Adults, children and young animals have their own sprites; a guard shows the weapon it carries; tame wolves
  wear a collar. Work, attack, aim, shoot, reload, graze, eat and rest have frames.
- **Lying.** Sleepers lie on bedrolls. The dead lie where they fell until their meat is gone, large ones half eaten and then
  bones (`CarcassMeat`, `CarcassDecayTicks` in the bridge; they come back after a load).
- **Nobody floats** (owner, 2026-12-22: "it looks as if it floats"). The shadow lay below and right of the feet; now it lies
  under them, wide enough for all feet of each look (`shadows` in `iso_atlas.json`), and a sprite stands on the middle between
  its feet, not on the lowest. Berry bushes have a shadow too. Whoever wades through tall wheat has it in front of the legs.
- **Facing.** Whoever strikes, shoots or casts turns to the target; builders face the wall they work on. An arrow or fireball
  flies to where its target is drawn, not to the cell it left.
- **Places.** Nobody stands in the middle of a bush or on a stump, and two who share a place stand a little apart.
- **Buildings** fill their cell. Whoever crosses that cell is drawn behind its walls until out of them; whoever passes
  in front goes along the foot of the walls instead of cutting the corner.
  They cast a shadow on the ground, none by lamp light. Ruined towns show ruins. The square that stood for a lantern is gone.
- **Trees** stand small and large; none of the giant ones within a town. Oaks turn one by one in autumn and are bare in winter,
  pines carry snow, and snow patches spread over the ground in winter.
- **Zoomed out** below 0.5 (was 0.75) all trees and bushes are baked into one sorted layer; above it they are sorted with houses and
  creatures. The wheel's last stop outwards is one of its own steps, so the way back in lands on the crisp zooms again.
- **Ground.** Seven drawn surfaces, laid with shifted patches so that they do not repeat. Path, sand and mud were never drawn
  and are still made by the shader.
- **Owner, 2026-12-22: "the houses look odd".** The slate house was drawn with two storeys on one cell, 9.5 m tall and 5.6 m
  wide. The importer takes the upper storey out (`STOREY` in `iso_buildings.py`), so it is as tall as the thatched cottage.
- **Importer.** `import_iso_art.py` runs `iso_creatures`, `iso_lying`, `iso_buildings` and `iso_ground` side by side, then
  `iso_seasons`; they share `iso_common`. The same sources give the same bytes.

## Where the art is not used exactly as drawn
- Drawings on a finer grid than 34 px per metre (people and animals on most sheets) are reduced by picking one drawn pixel per
  texel. Lying people, carcasses and ruins are averaged within the dark or the light pixels of a texel. The slate house,
  `oak_0`, `oak_1`, `oak_3` and the four pines were drawn coarser and are enlarged by repeating lines.
- The thatched cottage (sheet 39) had the reference villager in front of its door wall; 51 pixels there are copies from beside it.
- The dead deer lose their antlers, because the living deer has none; one archer's face comes from his fourth step.

## Not done
- **Missing pictures**, only in the owner's Gemini chat: `39d-cottage-204-cell.png`, `41k-house-tile-204-cell.png` (the importer
  picks both up when they lie in the source folder), `57-ground-grass-b-204-cell.png`, `58-ground-grass-c-204-cell.png`.
- The dragon has only its standing pose: sheet 12c would have to be enlarged 1.4 times and its attack is cut off by the edge.
- Back views of grazing or resting sheep and eating or biting wolves were never drawn; the front view is used.
- The ruins are another, lower drawing than the houses. Well and market stall are in the atlas but no simulation places them.
- The thatched cottage's door is lower than a person (44 texels against 58); the redrawn cottage 39d mends it.
- A dead dragon is the standing one turned on its side, and demon guards shoot without a bow in their hands: never drawn.
- Fields by a lake and some trees at a wood's edge reach a little into the shallow water (older than this task).
- Snow does not lie on roofs. Rabbits are drawn on the large side (0.68 m with the ears up).
- Individuals of one species are all drawn at one size. `EntityDetails.SizePercent` is there on `feat/SIZE-body-sizes`; drawing it
  comes after both are merged.
- After a load, whose meat is left on a cell with several bodies is guessed (the last to die): the save has one heap a cell.
- When several ticks share a frame (high speed, few frames), an archer's shoot frame can be left out; the arrow is still drawn.
- For integration: KNOWN_ISSUES P1, P2 and P5 are out of date (children, lying people, carcasses, archers and arrows are drawn now;
  P5's missing `Shoot` key and event line remain).

## Checks (2026-12-22, on the committed code)
- `godot-mono.console.exe --headless --path Game res://Tests/<name>Acceptance.tscn`: Art, Settlement, Observer, GodTools,
  Presentation, Effects, Possession and Mood all exit 0 with their PASS line.
- `dotnet run --project Tests/Simulation.Tests -c Release`: 268/268 test groups passed (`Simulation/` and `Tests/` are main's own code).
- `python tools/art/import_iso_art.py` twice: the same bytes.
- `ArtAcceptance` was run against 15 deliberately broken versions (shadow moved aside, no turn to the target, wrong look for a
  crossbow, broken ground shader, giants in town, no snow, and so on): it fails on 14. It does not catch a body that turns
  whole again when new meat falls on its cell, because that never happens in the test's world.
- Frame time at 1280 x 720 with 180 people, over the densest wood, other programs running: 13 ms at zoom 0.8, 16 ms at 0.56 (the
  last step with every tree sorted), 13 ms at 0.3. In town 9 to 13 ms at every zoom (one run each).
- Pictures of the real game looked at: early morning, day, night, winter, builders at work, four zooms.
- Independent review: four reviewers. A second agent checked the findings on the importer and the renderer; that check was stopped
  before the other two parts, whose findings I judged myself. What was confirmed is fixed or listed above.
- A fifth reviewer read the fixes: seven findings, all fixed, and rechecked by the same reviewer. One more came out of that (a
  half-eaten body looked whole when another fell on its cell), fixed after the recheck.
- 9,000 frames at 60 a second followed one by one: nobody at or in a building moves further in a frame than its walking pace.
