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

## Smooth ground and scenery (2026-12-08)
The owner asked for a prettier map like their reference: continuous grass, natural shores, woods that read as woods.
- `Game/Presentation/Shaders/terrain.gdshader` paints the ground per world pixel instead of per diamond tile.
  - `MapRenderer.BakeFields` bakes one signed distance field per terrain class (water, forest, mountain, snow) into a
    texture with one RGBA8 texel per cell. Bilinear sampling gives smooth borders; a slow noise warp
    makes them wander (at most a quarter of a cell, so even a one-cell pond stays over its own cell).
  - Shores get a wet-sand line, a sand bank, a light waterline, a shallow band and deep water with slow ripples.
  - Grass is four greens in soft patches with sparse tufts and flowers; the forest floor is dark moss.
  - Every cell centre still shows the simulation's own terrain (Presentation acceptance checks all cells with
    `GroundClassAt`, which decodes the fields as the shader does).
- Scenery (presentation only, not resources): 2-3 trees on each forest cell, the odd boulder on mountains and reeds on
  grass beside water, each with a soft shadow falling lower right. Scenery keeps clear of the cell centre (where a Wood
  node stands), of any house or field, and of a 3-cell clearing around each town centre.
- Zoomed in (zoom 0.75 and up), scenery is depth-sorted with creatures each frame, so someone can walk behind a tree.
  Zoomed out, it is drawn once into a baked layer (`FarScenery`); shadows are always baked (`SceneryShadows`).
  - Measured, whole map in view: drawing everything per frame took about 95 ms; with the baked layers the per-frame
    draw is under 1 ms. The terrain shader costs about 6% (147 against 156 fps at zoom 1).
- The wheel now zooms out until the whole map fits, and the space outside the map is a dark slate colour.
- The ground is lit like the sprites: night darkens it and the town lamps glow on it (an `unshaded` first version
  stayed bright at night).
- Zoomed out, the baked layer still draws scenery on a house or field cell outside the town clearing (only the
  zoomed-in path skips occupied cells); creatures are a few pixels tall there.

![whole map](ISO-overview.png)
![town with the smooth ground](ISO-smooth-ground.png)
![night: the ground darkens and the store lamp lights it](ISO-night-ground.png)

## Fields, fences, paths and roads (2026-12-08)
`Game/Presentation/GroundMarks.cs` derives presentation-only marks from simulation read models (towns, houses, farm
plots) and never feeds anything back (Settlement acceptance checks the state hash is unchanged):
- Furrowed soil fills every plot cell. The shader paints it, so neighbouring plots form one continuous field, and it wins
  over the warped waterline, so water never cuts into a fenced field. Bare plots no longer draw the `farmland` sprite.
- Fences stand on every plot edge that does not face another plot, a house, the town centre or a gate. A gate is the
  first cell of a route out of the centre: routes usually leave diagonally between two plots, and the gate keeps them
  from running through a fence corner.
- A dirt path runs from every house to its town centre, a trampled yard surrounds each centre, and a road joins each
  town to its nearest neighbour. Routes are a cheapest path over land (Dijkstra, 8 directions): water is impassable,
  diagonals never cut a water corner, houses are walls, fields cost extra, and forest, snow and mountain cost more
  than grass. Two rounds of Chaikin smoothing turn the cell staircase into curves, stamped into a mask with 4 texels per
  cell.
- Scenery keeps off paths and fields. Forest shores run straight down to the water; sand banks are only on grass.
- The marks are rebuilt only when a town, house or plot appears, moves or disappears. Each search stops once all its
  targets are reached.
- Zoomed out, single-pixel ground detail fades out, so the map does not twinkle while panning.
- Zoomed out, scenery on a resource node's cell and the cells in front of it is drawn again in depth order, so a
  harvestable tree never covers a scenery tree standing in front of it.
- Back fences sort between whatever stands behind them and the plot, so the crop hides the fence foot and a bush
  behind the fence stays behind it.

Before merging, a review workflow ran three independent reviewers, and a skeptic tried to refute each finding. It
confirmed 11 findings: all are fixed, and the acceptance tests now check them. The Settlement acceptance checks:
- every route starts at a town centre and ends at a house or a town, steps cell by cell and never crosses water or a
  house;
- a road joins the towns and paths lead to houses;
- there is soil under every plot;
- the fence count is exact;
- no scenery stands on a path, a field or a town clearing.
The Presentation acceptance checks that every forest cell outside those carries at least two trees.

![fenced fields and paths](ISO-fields-paths.png)
![the road between towns](ISO-road.png)

## Screenshots (Godot `--write-movie`, seed 1)
![town at noon](ISO-town-noon.png)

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
- The ground tiles from `01-terrain.png` are now only the shape the ground shader paints into; its colours are its own.
- Sleeping and dead people are still their standing frame turned on its side (the owner found it unreadable); the lying
  frames are asked for in prompt 13.
- The dragon redo (prompt 12b) is a red fire-breathing dragon with two legs and wings as forelimbs, as the owner chose.
- Fields are fenced on cell edges only (no gates other than the route gates); paths have no bridges, so towns on
  different landmasses get no road.

## Tests
- Simulation 238/238 and the golden hash are unchanged (no simulation change).
- All 7 Godot acceptances pass. New checks:
  - Presentation: ground tiles sit exactly at `Iso.Feet` at the four map corners, and the projection round-trips.
  - Effects: every living person, animal, and dragon is drawn from its own species' isometric sprite at real size and faces its on-screen step (`FallbackFrames == 0`).
