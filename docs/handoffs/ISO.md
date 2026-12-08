# Handoff ISO (Claude Code, 2026-12-08)
Branch `feat/ISO-isometric`. Projection `Game/Presentation/Iso.cs` (ADR A018); renderer `Game/Presentation/MapRenderer.cs`;
art import `tools/art/import_iso_art.py` (run `python tools/art/import_iso_art.py [preview.png]` after adding art).
See `docs/reports/ISO-isometric.md`.

When Antigravity delivers `02b-trees-rocks.png` and `12-dragon.png` (into `Assets/Source/iso-art-2026-12-08/`):
- Add them to the import tool. Trees should be about 107 px (10 m) and pines 128; the dragon 69 px standing.
- Replace `DrawResource`'s fallback props and the dragon branch of `SpriteOf`. Update the dragon check in
  `Game/Tests/EffectsAcceptance.cs`, which still expects the owner sheet.
