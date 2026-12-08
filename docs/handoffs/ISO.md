# Handoff ISO (Claude Code + Antigravity, 2026-12-08)
Task ID: ISO | agent: Claude Code (Antigravity drew the art and made a first import) | branch: `feat/ISO-isometric` | state: IN_PROGRESS

- Projection: `Game/Presentation/Iso.cs` (ADR A018).
- Renderer: `Game/Presentation/MapRenderer.cs`.
- Art import: `tools/art/import_iso_art.py`. After adding art, run `python tools/art/import_iso_art.py [preview.png]`.
- Effects: `Game/Presentation/EffectsLayer.cs`. Only physical acts get an effect; pixelfx was removed.
- Reports: `docs/reports/ISO-isometric.md` and `docs/reports/ISO-effects.md`.

## Latest changes
- **Fields, fences, paths and roads** (`GroundMarks.cs`): see "Fields, fences, paths and roads" in the report. A review
  workflow confirmed 11 findings; all are fixed and tested.
- **Smooth ground and scenery.**
  - `Shaders/terrain.gdshader` gives organic borders, sand banks and textured grass.
  - Forest cells get scenery trees with shadows; zoomed out they come from a baked layer.
  - The camera can zoom out to the whole map.
  - See "Smooth ground and scenery" in the report.
- **Art requests for Antigravity**, waiting for the owner to paste them:
  - 12b: a red fire-breathing dragon with two legs and wings as forelimbs, in true isometric views;
  - 13: lying frames for sleeping and dead people.
- **Trees, rocks and the dragon.** `02b-trees-rocks.png` and `12-dragon.png` (Antigravity) are imported.
  - Antigravity's first import resampled them on the wrong pixel grid and enlarged trees and the dragon by a non-whole factor.
  - Claude Code changed the import: the right grid (256 x 143), trees and dragon at 1x, small props shrunk to real height.
  - Trees are not mirrored and stand on the cell centre.
  - Enclosed holes in crowns are filled.
- **Effects.** Kept: fireball, blunt hit, heal ring and wolf claw marks. Everything else was removed.

## Tests
- Simulation: 238/238; `git diff main -- Simulation` is empty.
- All 7 Godot acceptances pass.

## Next step
- When `12b-dragon.png` arrives (a red two-legged dragon, wings as forelimbs; it replaces the `dragon` sprites):
  - measure its grid;
  - make the dragon's CREATURES entry 6 columns (idle, walk_0..3, attack);
  - update `MapRenderer.Column` for the dragon and the dragon size check.
- When `13-lying.png` arrives: import sleep and dead frames, and use them in `DrawCreature` instead of the turned frame.
- Look gaps still open: creature contact shadows.
- Then review, merge `--no-ff` to `main` and re-export the build. Ask before pushing.
