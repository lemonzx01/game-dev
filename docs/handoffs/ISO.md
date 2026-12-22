# Handoff ISO (Claude Code + Antigravity, 2026-12-08)
Task ID: ISO | agent: Claude Code (Antigravity drew the art and made a first import) | branch: `feat/ISO-isometric` | state: IN_PROGRESS

- Projection: `Game/Presentation/Iso.cs` (ADR A018).
- Renderer: `Game/Presentation/MapRenderer.cs`.
- Art import: `tools/art/import_iso_art.py`. After adding art, run `python tools/art/import_iso_art.py [preview folder]`.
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
- **Art session, 2026-12-11 night (Gemini web, prompts 52-63, batch 12 of the prompts doc).** The crops and the ground
  cells, on a 16:9 canvas. The ratio is a setting of the chat's prompt box and is now 16:9 (2720 x 1530 px pictures on
  the 8.5 px grid); set it back to 9:16 for more buildings or scenery in batch 11's layout. Every picture has the same
  diamond, 222 x 115 art px, and the same villager, 50 art px tall here, so sizes are read on the grid. A 204 x 102 px
  cell is cut from the diamond at one art px per game px: from the lower corner upward for the crops, from the middle
  for flat ground. The wheat stands 18 art px above the soil ripe, 14 half grown and 0 just come up. The owner
  downloaded these the same night and they are committed in `Assets/Source/iso-art-2026-12-08/`, the same pixels saved
  as PNG: `52-crop-ripe-204-cell.png` (the wheat plot ripe), `53-crop-tall-204-cell.png` (half grown),
  `54-crop-young-204-cell.png` (just come up), `55-ground-farmland-204-cell.png` (bare farmland),
  `56-ground-grass-a-204-cell.png` (meadow grass), `59-ground-forest-204-cell.png` (forest floor),
  `60-ground-rock-204-cell.png` (rock), `61-ground-snow-204-cell.png` (snow), `62-ground-shallow-204-cell.png` (shallow
  water) and `63-ground-deep-204-cell.png` (deep water). Kept and still only in the chat, to be saved as
  `57-ground-grass-b-204-cell.png` (grass with wildflowers) and `58-ground-grass-c-204-cell.png` (rough grass). Not
  drawn: a path, sand and mud (Gemini refused four requests in a row after 63; to be asked again later). Then the
  importer: ground and crops on 204 px cells (`TILE_W` is 64 today).
- **Art session, 2026-12-11 evening (Gemini web, prompts 41j-47, batch 11 of the prompts doc).** The owner: image
  generation goes to Gemini. Kept, all at the scale of 40b and 39d (the same villager, 58 art px, in every picture): the
  L-shaped tile house 41k (3.03 x 4.05 villager heights, 90 % of the asked height, the door as tall as a person), the
  well 42 (1.35 x 1.94), the market stall 43 (1.62 x 2.01), the storehouse 44b, a plank barn of 40b's kind (3.01 x 4.77,
  a cart door 1.48 villager heights tall), and a house going up in three stages on one footing: 47 the footing with
  stacked timber and stones, 46 the wall frame, 45 the wall and roof frame (3.0-3.1 wide; 1.90, 2.84 and 3.93 tall).
  The owner downloaded 42, 43, 44 (the storehouse with a low door), 44b, 45, 46 and 47 that evening (1530 x 2720 JPEGs):
  they are committed in `Assets/Source/iso-art-2026-12-08/` as `42-well-204-cell.png`, `43-market-stall-204-cell.png`,
  `44-storehouse-204-cell.png`, `44b-storehouse-204-cell.png`, `45-site-3-roof-frame-204-cell.png`,
  `46-site-2-wall-frame-204-cell.png` and `47-site-1-footing-204-cell.png`, the same pixels saved as PNG. The small
  scenery made after that (prompts 48-50) the owner downloaded later the same evening, committed the same way: 48c,
  two berry bushes (with and without berries, about 1.4 m tall and 2.3 m across) and a knee-high oak stump
  (`48c-berry-bushes-stump-204-cell.png`); 49, a group of boulders (3 m across, 2 m tall) and a clump of cattails
  (2.6 m tall; `49-boulders-reeds-204-cell.png`); 50, a split-rail fence of four posts and three bays (1.1 m tall;
  `50-fence-204-cell.png`). Still only in the Gemini chat "Pixel Art Dragon Sheet": 41k (the later of the two L-shaped
  stone houses with a red tile roof) and 39d (the thatched cottage), to be saved as `41k-house-tile-204-cell.png` and
  `39d-cottage-204-cell.png`. Then import the
  houses, the building stages, the well, the stall, the storehouse and the scenery on 204 px cells (the fence by bays:
  a cell edge is about 2.2 bays). The crops and the ground cells came next, on another canvas (the night
  session above).
- **Art session, 2026-12-10 morning (Gemini web, prompts 39c-41i, batch 10 of the prompts doc).** Kept: the two-storey
  slate house 40b (92 % of the asked height, walls 2.8 villager heights as asked, the door as tall as a person, a nearly
  square footprint) and the one-storey thatched cottage 39d (88 %, the door about a person's height; better than 39).
  The built-in browser saved no download this time. The owner downloaded 40b (2026-12-10, Gemini's 1536 x 2752 JPEG): it
  is committed as `Assets/Source/iso-art-2026-12-08/40b-house-slate-204-cell.png`, the same pixels with no other change,
  and measures as on the page (a byte-identical copy is untracked in the main checkout's art folder, like the other
  sheets). 39d is still only in the Gemini chat "Pixel Art Dragon Sheet", the fourth picture from the end (the tenth
  since the 2026-12-11 session), for the owner to download as `39d-cottage-204-cell.png`. The L-shaped tile house came out at 57-78 % of the asked height in five new
  pictures (41-41d, 41h), its door about two thirds of a person, and three edits in Gemini's editor kept a full
  two-storey mass (41e-41g; the editor replaces a picture in the chat, so they were undone and 40b and 39c are as they
  were). A redraw of 39d (41i, the last picture of that chat) kept its size, 88 %, but drew a square cross-gabled house,
  not the L. Open with the owner then: the tile house (take 41i, accept 41, raise its walls in the importer, which edits
  the drawn art, or try Antigravity); settled on 2026-12-11 by 41k, above.
- **Art session, 2026-12-09 evening (Antigravity, prompts 35-37c): nothing usable yet; two limits found.** The
  measurements are in the prompts doc after prompt 35. The images stay untracked in the main checkout's art folder.
  - Size: the generators draw about 240-270 art pixels along an image's short side and 430-480 along its long side. A
    two-storey house at true size on a 333 px cell (about 334 x 400 art px at the 58 px villager) is over that on both
    sides; on a 204 px cell with true heights (about 204 x 350) it fits a 9:16 image. 35 came out at 63-69 % of true
    size; 35b copied 35's house and only shrank the villager.
  - Poses: with an earlier true-size image attached the tool copies it (37) or mirrors it (37c); without one the
    villager's size drifts (37b), so a second pose of one creature at one scale has not worked. The dragon's walk and
    attack are on hold; the renderer can bob the idle frames, as `back_walk` already reuses the idle frame.
  - This settled the world scale: 204 px cells with true heights (the ground drawn at about 0.6 of true size, as many
    isometric games do) let every building be drawn at one texel per art pixel, where 333 px cells would need buildings
    drawn at half resolution and shown at 2x. The owner chose 204 px (below, "World scale decided: 204 px cells").
  - Houses on the 204 px cell (prompts 39-40, batch 9): 39, the thatched cottage, has the narrow, tall shape and is kept
    (on its own grid its footprint is 185 art px, 91 % of the cell; its door 0.83 of a 58 px person; the reference
    villager's head covers the door wall's bottom edge, so the cut must separate him and repaint a few wall pixels, with
    the owner's agreement). 39b (worded more
    strongly) and 40 (the two-storey slate house, 63 % of the asked height, storeys lower than a person) are not
    usable. Antigravity draws houses at 63-85 % of the asked height against the villager however it is asked. Open with
    the owner: the slate and tile houses in Gemini (whose 30b got the door right), or raising walls in the importer by
    repeating rows of the wall band (an edit of the drawn art). Nothing is imported yet.
- **Owner art direction (2026-12-09): keep the drawn detail.** The owner saw the tamed wolf at game size (10 px) and
  could not make it out. They asked that in-game sprites look like the source sheets: nothing shrunk to mush, nothing
  added, only the sizes differ between things. When ISO resumes:
  - import every sprite at its native art grid (one art pixel = one texel). No `scale()` down to the real-size px, no
    added `outline()`, no collar paint (at native size the collar shows clearly);
  - keep real-size ratios by display size, not by shrinking the texture. Either draw each sprite at a scale with a
    default camera zoom that shows a person at about 59 screen px, or raise the world pixel scale to about 35 px per
    metre (TILE_W about 208) so people and wolves draw 1:1 (decided later the same day: the world scale is raised, a
    204 x 102 cell with heights at 34 px per metre; see "World scale decided: 204 px cells" below);
  - native heights measured (art px): human 48-62, guard 39-50, demon 46-55, sheep 19-32, deer 35-52, rabbit 25-53,
    wolf and tamed wolf 26-40, dragon 57-63, lamb and fawn 19-32, pup and kit 18-31. The drawn sizes do not follow real
    size (the rabbit is drawn as tall as a person, the dragon about the same), so those still need resizing;
  - this supersedes the "In game" px column of the real-size table in `docs/prompts/antigravity-isometric-art.md` and
    the collar-paint fix below.
- **World scale decided (2026-12-09): real proportions.** The owner answered "เอาตามสัดส่วนจริงเลย":
  - the dragon, houses, trees and ground tiles are redrawn at true size against the 58 px person: a cottage about
    200 px wide, the dragon about 220 px tall;
  - the world therefore goes to 34 px per metre; the cell size was settled that evening (204 x 102 px, "World scale
    decided: 204 px cells" below).

  The owner also said animals of one kind are not all one size: there are small and large ones, and pack leaders. The
  simulation has no body-size trait and no packs; the only inherited per-animal traits are personality traits
  (`Simulation/SimulationWorld.Psyche.cs`). Showing size differences therefore needs a simulation task first.
  - Batch 8 (prompt 28 onward) draws the big things at true size. Each big sheet has a reference villager in the image,
    and the importer gives the sheet its own grid so that he comes out 58 px tall.
  - `28-dragon-true-size-idle.png` (2026-12-09) worked: with grid 481 x 271 the dragon is 237 px tall and 332 px wide,
    4.1 villager heights (3.8 asked), and its pixel detail holds. One pose fills one image.
  - Antigravity's image tool returns 1344 x 756 JPEG, saved as PNG.
  - 29b, the back view, was accepted: 28 and 29b give the dragon's idle pose facing both ways.
  - From 30 on the images come from Gemini in the Claude app's built-in browser (the owner's Google account), because
    Antigravity's image quota ran out. Prompts are text only there. 30 drew the cottage too small for the villager (its
    door shorter than him); the redo 30b has the door a little taller than him, and walls and roof 10-20% under the asked
    sizes, about the size of a real small cottage. Its art pixel is about 5.75 file px, so the villager is about 60 px.
  - Trees come in sizes, as in the real world (owner, 2026-12-09). 31 is a big old oak (about 9.2 m, 5.4 villager heights;
    chunkier pixels, the villager about 36 art px); 32 lines the oak up at three younger ages (about 1.1, 2.9 and 5.5 m,
    each about three quarters of the size asked). 33 lines a Scots pine up at three ages (about 1.15, 2.85 and 4.7 m) and
    34 is a tall mature pine (about 12.2 m, 7.2 villager heights, crown about 6.5 m across); 33 has a stray oak sprig that
    the cut drops. Gemini draws the trees with art pixels 1.13-1.27 times coarser than the villager's, so the import
    chooses between true size (uneven pixels) and crisp pixels (trees that much smaller). The renderer can give each
    forest tile its own size; trees that grow over time would need a simulation task. Next: other kinds, then buildings
    and ground, after the world scale below.
  - **World scale decided (owner, 2026-12-09 evening): 204 px cells, heights true.** Asked to choose between a 204 px
    and a 333 px cell, with 204 recommended, the owner answered "เอาที่นายแนะนำอะ". A 6 m cell is a 204 x 102 px
    diamond (TILE_W about 204-208, the plan of record); heights are true at 34 px per metre (the villager 58 px); ground
    distances are drawn at about 0.6 of a true 2:1 view, so a building is drawn narrower than its true footprint and
    fits its one cell (the thatched cottage about 204 x 263 px, the two-storey house about 204 x 350). Creatures and
    trees keep their drawn proportions. 30b (a true 334 px footprint) is redrawn narrower first (prompt 39, batch 9 in
    the prompts doc), then 35's slate house (40) and 36's L-house on the same footprint. The background, from the
    read-only planning workflow: in a true 2:1 view with the villager at 58 px (34 px per vertical metre), a 6 m square cell is 333 x 167 px; the importer's "flat rule" (6 m = 204 px
    across) draws everything 1.63 times too tall for its footprint. Either tiles become 333 px wide so a 6 m house fits
    its one cell (at zoom 1 a 1920 px window then shows about 6 cells across), or tiles stay about 204 px and a cell is
    about 3.7 m, so true-size houses and big trees overhang their cell by about 1.6. The renderer study recommends one art
    pixel = one world pixel at integer zooms either way, and drawn size classes (not scaling) for size within a species.
    The real-size table's metre column and the batch 8 header targets in the prompts doc follow this choice; the
    table's 64 px "In game" column does not (it now carries a superseded note).
    Measured on 30b: the cottage is 1915 px wide against the villager's 344 px, so with a 58 px villager it is about
    323 px wide. Gemini draws a real footprint (about 6 x 5.5 m), which fits one 333 px cell and would overhang a 204 px
    cell by about 1.6.
  - The read-only planning workflow (houses, trees, ground, size differences within a species) has reported; its
    results are summed up in the bullet above.
- **Art batch 6 sent (2026-12-09):** prompts 22-25 in `docs/prompts/antigravity-isometric-art.md` redraw the
  off-scale subjects at true size against the villager (rabbit and kit, human child, demon child, guard), one image per
  message, 22 first. Then open for the owner, since decided (see the two "World scale decided" bullets above): the world scale. People drawn at full detail are about 58 px, so with real
  proportions a cottage is about 200 px wide and the dragon about 220 px tall. Either houses, trees, ground tiles and
  the dragon are redrawn that large, or buildings stay stylised small (64 px cells) and only creatures keep real
  ratios with each other. The dragon has since been redrawn at true size (28, 29b).
  - `22-rabbit-true-size.png` arrived and was checked: same pixel size as the villager sheet (its reference villager is
    58 px). Adults 14-29 px (0.24-0.50 of a person; about 0.25 was asked, so still drawn a little large but clearly
    small), kits 12-22 px (about 0.75 of an adult; 0.5 was asked). Rows 1 and 3 face down-right, rows 2 and 4 are back
    views facing up-right, 7 frames each. Usable; a kit-only redo is optional. Cut the reference villager off (the
    leftmost blob, x < 30 on the 240 x 135 grid).
  - `23-child-true-size.png` arrived and was checked: the child is 0.70-0.73 of the reference villager (0.68 asked);
    front and back rows of 5, 2 lying frames (0.30 of the villager tall). In both 22 and 23 the subjects are drawn
    with finer pixels than the reference villager, so take each sheet's scale from its reference villager (sample the
    image so he is 58 px; the 240 x 135 grid does that) rather than from the subjects' own pixel grid, which would make
    them too big.
  - `24-demon-child-true-size.png` arrived and was checked: the demon child is 0.67-0.69 of the reference villager
    (0.68 asked), front and back rows of 5. Mistake: the first of the 2 lying frames is a human child copied from sheet
    23; import only the second (the demon child) and mirror it if a second direction is needed. The owner asked why the
    demon is so small: it is a child, and the villager beside it is only the size reference; the adult demon (sheet 07)
    stands as tall as a villager.
  - `25-guard-true-size.png` arrived and was checked: 2 rows of 7 (idle, walk 1-4, standing guard, spear attack),
    57-58 px on the 240 x 135 grid like the villager (sheet 05: 47-61), the attack lunge 45-46 px. It has no reference
    villager in the image and darker magenta lines (about 200, 0, 195) around each frame; `background()` already keys
    those out, so all 14 frames come out as separate subjects.
  - Batch 7 (prompts 26-27): the owner asked for guards with a bow or a crossbow. The simulation has none yet (guards
    use the spear, only casters shoot, with Firebolt), so these sheets wait for a ranged-weapon task.
    - `26-archer-guard-true-size.png` arrived and was checked: 2 rows of 7 as asked (idle, walk 1-4, drawing, after
      release), 51-53 px tall (the spear guard measures 57-58 only because his upright spear rises above his helmet),
      flat background with no frame lines. The bowstring is a 1 px white line; check it survives `rgba()`.
    - `27-crossbow-guard-true-size.png` arrived and was checked: 2 rows of 7, 49-53 px. It drew only 3 walk frames
      (idle, walk 1-3, aiming, after the shot, reloading with a foot in the stirrup; 8 were asked): play walk as 2, 3,
      4, 3. It has the same darker magenta frame lines as sheet 25, which `background()` keys out.
- **Art sheets 12b-21 committed (2026-12-09)** in `Assets/Source/iso-art-2026-12-08/`, byte-identical to the copies
  Antigravity saved in the main checkout, where they are still untracked. Before merging ISO into main, move those
  untracked copies aside, or git refuses the merge ("untracked working tree files would be overwritten").
- **Art batch 2 arrived (2026-12-09, Antigravity):** `14-carcasses.png`, `15-ruins.png`, `16-winter.png` (prompts 14-16 in
  `docs/prompts/antigravity-isometric-art.md`), saved in the main checkout's `Assets/Source/iso-art-2026-12-08/` together
  with `12c-dragon.png`. Checked: 6 / 6 / 10 items as asked, near-magenta background with faint shadows like the earlier
  sheets (the importer copes). To do when ISO resumes:
  - draw carcasses (not drawn at all today): fresh, half eaten or bones by the carcass's meat left; large (deer, sheep)
    or small (rabbit) by meat at the kill;
  - draw an abandoned town's houses, storehouse, well and stall with the ruin sprites (today only the label says "ruins");
  - in winter swap trees, bushes, boulders and roofs for the snowy sprites.
- **Art batch 3 arrived (2026-12-09, Antigravity, sent by Claude Code at the owner's request):** `17-autumn.png` (prompt 17),
  1344x756, in the same folder. Checked: 9 items as asked (trees A, B, C in autumn colour, tree A half bare, the berry bush;
  dry grass A, grass B with fallen leaves, leaf-litter forest floor, harvested farmland), magenta background, tiles with the
  same thin side edge as `01-terrain.png`. To do when ISO resumes: in autumn swap the deciduous trees and the berry bush,
  and the grass, forest-floor and farmland tiles (late autumn: the half-bare tree A).
- **Art batch 4 arrived (2026-12-09, requested from Antigravity by Claude Code with the owner's standing permission):**
  `18-children.png`, `19-lamb-fawn.png`, `20-pup-kit.png` (prompts 18-20, 1344x756 each): children and young animals,
  drawn as adults today. Import: read the life stage from the cached details (as `IsGuard` does for the job) and draw
  juveniles with these sprites. Picks, checked frame by frame at 2x (row, column from 1; "left" = faces down-left, mirror
  it):
  - 18: rows 1-4 have 5 columns (idle, walk 1-4): human front, human back, demon front, demon back. Row 5 has 4 lying
    frames in 4 equal cells: human on a bedroll, human curled up, demon on a bedroll, demon curled up.
  - 19 front: lamb row 1 (columns 3-7 left), fawn row 3 (columns 3-6 left). The lamb's row 2 also has down-right walk
    2-4 (columns 3-5) and rest (column 7), unmirrored. Back: not usable (the lamb's row 2 shows the face in every frame;
    the fawn's row 4 shows the rump only in walk 1-4, columns 2-5), so `19b-lamb-fawn-back.png` (prompt 19b, 2 rows x 7)
    was requested the same day for both back rows. It arrived the same day and is right: row 1 lamb, row 2 fawn, all 7
    frames facing up-right from behind (idle, walk 1-4, graze, then rest for the lamb and alert for the fawn). Use 19's
    front rows with 19b's back rows.
  - 20: as asked. Pup row 1 front, row 2 back; kit row 3 front, row 4 back in the adult rabbit's style (eye visible at
    the side, as in `10-rabbit.png`'s back row).
- **Art batch 5 arrived (2026-12-09, the owner chose it; sent by Claude Code):** `21-tame-wolf.png` (prompt 21, 1344x756):
  the grey wolf with a thick red collar, to draw tamed wolves (`TamedTo` from the cached details, as `IsGuard` reads the
  job). Checked at 2x: row 1 has 7 frames facing down-right (idle, walk 1-4, eat, attack with open jaws); row 2 shows the
  wolf from behind with the collar, facing up-left in columns 1 and 3-7 (mirror them, as the adult wolf's back row) and
  up-right in column 2. The collar shows in every frame.
  **At game size it does not**: through the importer's own pipeline (`native`, `rgba`, `frames`, `scale` to 8 px,
  `outline`) the collar blends into a dull red-brown smudge, 0-1 clearly red pixels per frame, hard to tell from the
  wild wolf. Import fix, tested on all 14 frames: in the full-size frame mask the collar (r - g > 60 and r - b > 60),
  box-shrink the mask to the sprite's size, paint pixels with at least 15% coverage (196, 32, 32) before `outline`.
  That gives 2-5 red pixels per frame, a clear red collar at 3x zoom; the wild wolf's sheet has no such pixels.
- Frame cut checked for batches 4 and 5 with the importer's own `subjects`/`frames` on a simple background key: 18 splits
  into rows of 5, 5, 5, 5, 4; 19, 19b, 20 and 21 into rows of 7 (21's gaps are tight but wider than `11-wolf.png`'s).
  These 1344x756 sheets need their art-pixel grids measured and added to `GRIDS` (the default is for 1376x768).
- When `12b-dragon.png` arrives (a red two-legged dragon, wings as forelimbs; it replaces the `dragon` sprites):
  - measure its grid;
  - make the dragon's CREATURES entry 6 columns (idle, walk_0..3, attack);
  - update `MapRenderer.Column` for the dragon and the dragon size check.
- When `13-lying.png` arrives: import sleep and dead frames, and use them in `DrawCreature` instead of the turned frame.
- Look gaps still open: creature contact shadows.
- Main moved on (2026-12-09): LR, MKT, RG and PP are merged (state schema 32, Simulation.Tests 268/268, golden
  `C33CC8E1…`). At the ISO merge `docs/DECISIONS.md` conflicts (A018 here and RG's A019 on main both follow A017; keep
  both, A018 first), and so does the prompts doc (main's 27a4664 added a redo prompt for trees and rocks). Sheets 22-40,
  among them 26-27, the archer and crossbow guards that RG's `EntityDetails.Weapon` needs, were committed here on
  2026-12-10, byte-identical to the untracked copies in the main checkout; as with 12b-21, move those copies aside before
  the merge.
- Merged to `main` up to ca2c15e with UX1 on 2026-12-22 (3450e39). Next: import the later sheets on a new branch from
  `main`, then re-export the build. Ask before pushing.
