# ISO: isometric view (Claude Code, 2026-12-08)

The owner asked for an isometric look like their reference pictures, with real proportions between everything.
Antigravity generated the images (`docs/prompts/antigravity-isometric-art.md`); Claude Code did the import, the renderer and
the tests. The simulation is unchanged (`git diff main -- Simulation` is empty, golden hash unchanged).

## What changed
- `tools/art/import_iso_art.py` turns the 11 generated sheets into `Game/Assets/Art/iso/iso_atlas.{png,json}` and
  `iso_ground.png`:
  - It reads each 240 x 134 art-pixel image (median per art pixel) and keys out the magenta background.
  - Magenta blended into edges and into gaps between thin strokes (wheat, legs) is repaired from the nearest real colour.
  - It cuts by connected components, because the sheets do not follow the asked layout: the sheep sheet has 4 rows with
    mixed facings, the wolf sheet 3. Per-sheet picks normalise every sheet to a front (down-right) and a back (up-right)
    facing.
  - It scales everything to real size on a 64 x 32 tile (1 m about 10.7 px).
- `Game/Presentation/Iso.cs` is the one projection. Picking, camera follow, God tools, effects and town lamps all use it.
- `MapRenderer`:
  - Ground is an isometric TileMapLayer rebuilt per map revision. Water next to land is shallow and grass next to water
    is sand.
  - Houses (three styles, three building-site stages), farm plots (bare, young, tall, ripe), the town barn, resources and
    creatures are culled to the view and sorted back to front.
  - Creatures face the way their last step went on screen.
  - People asleep or dead lie on their side.
  - Sleepers in a house are hidden by it. Anyone on the town-centre cell or on a plot is drawn in front of it.

## Real size
- A person is 18 px, a sheep 11, a deer 19, a wolf 10 and a rabbit 6 (3 would be true size).
- Houses are 80 px wide (about 7.5 m) and the town storehouse 96 px (about 9 m). At 64 px the owner found them too small
  beside the fields and trees, so they now overhang their cell a little.
  - The storehouse is really 2 x 2 cells, but the simulation puts farm plots on the cells beside the town centre, so it is
    drawn on its one cell.
  - Both were enlarged with nearest-neighbour sampling (about 1.15x), which keeps hard pixel edges.
- Tall and ripe crop stalks were lowered from about 1.1 m to 0.65 m (`lower()` in the importer keeps the plot's footprint),
  so the fields beside the town centre no longer bury the houses.
- The old top-down sheet already drew people at 17 px and sheep and wolves at 10, so small animals are as small as before.

![town with grown fields](ISO-town-balance.png)

![real-size preview](ISO-real-size-preview.png)

## Screenshots (Godot `--write-movie`, seed 1)
![town at noon](ISO-town-noon.png)
![zoomed out](ISO-overview.png)

## Not done yet / known limitations
- Trees, stumps, berry bushes, boulders and reeds come from `02b-trees-rocks.png` and the dragon from `12-dragon.png`;
  no fallback sheet is drawn any more.
  - Both images are 4 image px per art px (256 x 143), not the 240 x 134 grid of the first eleven.
  - Trees and the dragon are imported at 1x, their native size: trees 59-78 px (5.5-7.3 m), the dragon 59-63 px
    (about 5.5 m). Enlarging to 10 m trees or a 6.5 m dragon would mean a non-whole factor, which made uneven,
    chunky pixels.
  - Small props shrink to real height: stump 0.65 m, berry bush 1.2-1.3 m, boulders 2 m, reeds 1.8 m.
  - Trees are never mirrored: all the art is lit from the upper left.
  - The bottom-middle dragon frame faced front-right in the source, so `dragon_back_walk` reuses the back idle frame.
- There are no lying, reading or dead frames: idle frames are turned on their side and greyed.
- Shores are whole-tile steps (no blended transition tiles).
- `grass_c` is imported but not used: its dark blotches read as shadows when tiled.

## Tests
- Simulation 238/238 and the golden hash are unchanged (no simulation change).
- All 7 Godot acceptances pass. New checks:
  - Presentation: ground tiles sit exactly at `Iso.Feet` at the four map corners, and the projection round-trips.
  - Effects: every living person, animal, and dragon is drawn from its own species' isometric sprite at real size and faces its on-screen step (`FallbackFrames == 0`).
