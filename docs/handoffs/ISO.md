# Handoff ISO (Claude Code + Antigravity, 2026-12-08)
Task ID: ISO | agent: Claude Code (Antigravity drew the art and made a first import) | branch: `feat/ISO-isometric` | state: IN_PROGRESS

- Projection: `Game/Presentation/Iso.cs` (ADR A018).
- Renderer: `Game/Presentation/MapRenderer.cs`.
- Art import: `tools/art/import_iso_art.py`. After adding art, run `python tools/art/import_iso_art.py [preview.png]`.
- Effects: `Game/Presentation/EffectsLayer.cs`. Only physical acts get an effect; pixelfx was removed.
- Reports: `docs/reports/ISO-isometric.md` and `docs/reports/ISO-effects.md`.

## Latest changes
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
- The owner says houses look too small and crops nearly hide them: balance building and crop sizes.
- Then the look-gap list, in order:
  1. Ground palette and stop-gap tile fixes.
  2. Remove the grass plates baked under buildings.
  3. Shadows.
  4. Fenced fields.
- Then review, merge `--no-ff` to `main` and re-export the build. Ask before pushing.
