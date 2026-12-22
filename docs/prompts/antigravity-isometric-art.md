# Antigravity: isometric art images only (2026-12-08)

## Message to paste into Antigravity
> Generate images only. Do not edit any code, docs, settings or git; do not commit; do not run builds.
> Use the prompts in `docs/prompts/antigravity-isometric-art.md`, in order, one image per prompt.
> Attach at most 3 style references per prompt from `Assets/Source/iso-reference-2026-12-08/`, as listed in the table below.
> If the server reports no capacity (503), wait and retry the same prompt later; do not change the prompt.
> Save each image as PNG, named exactly as given, into `Assets/Source/iso-art-2026-12-08/` (create the folder).
> Do not touch any other folder. When done, list the files you saved and the image tool/model used.

Claude Code does everything else (cleaning, cutting to exact pixels, sprite sheets, the isometric renderer, tests, commits).
The reference images are style reference only (unknown licence): never copy them into the game.

## References to attach (the tool takes at most 3)
| Images | Attach |
|---|---|
| 1 terrain | `0-overview-pair.png`, `4-close-river-bank.jpg`, `3-close-field-farmhouse.jpg` |
| 2 trees and rocks | `0-overview-pair.png`, `4-close-river-bank.jpg` |
| 3 houses, 4 town | `0-overview-pair.png`, `5-close-market-dock.jpg`, `3-close-field-farmhouse.jpg` |
| 5–12 characters and animals | `0-overview-pair.png`, `5-close-market-dock.jpg`, and `01-terrain.png` once it exists |

## Real proportions (applied by Claude Code when importing)
Image tools draw every subject at a similar size, so Claude Code rescales each sprite to real size. Antigravity only needs
consistent pixel density inside one image. Scale: one map cell is about 6 m, a 64 x 32 px ground diamond; 1 m is about 10.7 px.

Superseded in part (owner, 2026-12-09): sprites are kept at their native art grid, not rescaled (batch 6), and the cell
becomes a 204 x 102 px diamond with heights at 34 px per metre, with buildings drawn narrow to fit one cell (batch 9; ISO
handoff, "World scale decided: 204 px cells"). The "Real size" column still applies; the 64 x 32 cell, 10.7 px per metre
and the "In game" column are the old plan.

| Thing | Real size | In game (px tall unless noted) |
|---|---|---|
| ground cell | 6 m | 64 x 32 diamond |
| person (human, demon, guard) | 1.7 m | 18 |
| sheep | 1 m with the head up | 11 |
| deer | 1.8 m head up | 19 |
| wolf | 0.95 m with the head up | 10 |
| rabbit | 0.3 m | 6 (drawn a little large to stay readable) |
| dragon | 6.5 m tall standing, 16 m nose to tail, 20 m wingspan | 69 tall, 170 long (imported at 1x: 59-63 tall, about 5.5 m) |
| cottage | 6 m wide | 64 wide |
| storehouse | 12 m wide (2 x 2 cells) | drawn one cell (64) wide: the farm plots take the cells beside the town centre |
| deciduous tree, pine | 10 m, 12 m | 107, 128 (imported at 1x: 59-78, 5.5-7.3 m; a non-whole enlargement makes chunky pixels) |
| well, market stall | 3 m, 2.8 m | 32, 30 |
| child (human, demon), about 7 years old | 1.15 m | 12 |
| lamb, fawn | 0.6 m, 1.1 m with the head up | 7, 12 |
| wolf pup, rabbit kit | 0.45 m with the head up, 0.15 m | 6, 4 (both drawn a little large to stay readable) |

## Rules for every image
- Isometric pixel art, 2:1 projection (a ground tile is a diamond twice as wide as tall), light from the top-left.
- Crisp pixel art scaled up with nearest-neighbour: every pixel a clean square, no blur, no anti-aliasing, no gradients.
- Flat solid magenta background `#FF00FF` (not a checkerboard), no text, no labels, no frame, no drop shadow on the background.
- Items laid out on an even invisible grid with clear magenta space between them; nothing overlaps.
- Warm natural palette like the references: moss greens, earthy browns, slate greys, deep river blue.
- Original designs; do not name any game or artist.
- Aspect ratio 16:9 for sheets, 1:1 for single items.

Images are listed in priority order. If usage runs out, stop after any image: 1–5 are enough to start.

---

### 1. `01-terrain.png` (16:9)
```
Isometric 2:1 pixel art ground tile sheet for a medieval fantasy village simulation, same style as the attached references.
Twelve flat diamond floor tiles, each 64x32 pixels, in a 4x3 grid with magenta gaps:
grass A, grass B with small flowers, grass C with darker patches, forest floor with moss and leaves,
rocky grey ground with pebbles, snow, shallow water (light blue, see-through edge), deep river water (dark blue, faint ripples),
tilled brown farmland with furrows, dirt path, sandy riverbank, muddy shore.
Crisp pixel art scaled up 8x nearest-neighbor, flat magenta #FF00FF background, no text.
```

### 2. `02-trees-rocks.png` (16:9)
```
Isometric 2:1 pixel art prop sheet for a medieval fantasy village simulation, same style as the attached references.
Each prop stands on its own small diamond footprint 64x32 pixels, base centered at the bottom, in a 5x2 grid with magenta gaps:
round deciduous tree A, deciduous tree B, deciduous tree C (smaller), pine tree A, pine tree B,
tree stump with chips, berry bush full of red berries, berry bush picked bare, grey boulder cluster, riverside reeds.
Crisp pixel art scaled up 8x nearest-neighbor, flat magenta #FF00FF background, no ground shadows outside the props, no text.
```

### 3. `03-houses.png` (16:9)
```
Isometric 2:1 pixel art building sheet for a medieval fantasy village, same style as the attached references.
Each building sits on a 64x32 pixel diamond footprint, about 70 pixels tall, base centered at the bottom, in a 3x2 grid with magenta gaps:
stone cottage with brown thatched roof, timber-framed house with grey slate roof, stone house with red tile roof,
building site stage 1 (stone foundation and stacked timber), stage 2 (wooden frame, no roof), stage 3 (walls up, half a roof).
Crisp pixel art scaled up 8x nearest-neighbor, flat magenta #FF00FF background, no text.
```

### 4. `04-town.png` (16:9)
```
Isometric 2:1 pixel art sheet of village landmarks, same style as the attached references.
Base centered at the bottom of each, with magenta gaps:
a town storehouse barn on a 2x2 tile footprint (128x64 pixel diamond) with red roof and a hay cart,
a stone well (1 tile), a market stall with striped awning (1 tile), a small wooden dock with a rowing boat (1 tile),
farm crop tiles on 64x32 diamonds: young green sprouts, tall green crop, ripe golden wheat; a short wooden fence piece.
Crisp pixel art scaled up 8x nearest-neighbor, flat magenta #FF00FF background, no text.
```

### 5. `05-villager.png` (16:9)
```
Isometric pixel art character sheet, same style as the attached references, for a medieval village simulation.
A human villager about 32 pixels tall in a simple tunic, small proportions.
Two rows: top row facing down-right (front three-quarter view), bottom row facing up-right (back three-quarter view).
Each row, left to right: idle, walk 1, walk 2, walk 3, walk 4, working with a hoe, attacking with a short sword.
Feet on the same baseline in every frame, frames evenly spaced with magenta gaps.
Crisp pixel art scaled up 8x nearest-neighbor, flat magenta #FF00FF background, no text.
```

### 6–12. One sheet each, same prompt as 5 with the character line replaced
| File | Character line |
|---|---|
| `06-guard.png` | a human town guard in a tunic and leather armour with a spear and round shield |
| `07-demon.png` | a demon villager with small horns, a thin tail and faintly glowing eyes, same build as a person |
| `08-sheep.png` | a woolly white farm sheep (replace work/attack with: grazing head down, lying asleep) |
| `09-deer.png` | a brown deer (replace work/attack with: grazing head down, alert head up) |
| `10-rabbit.png` | a small brown rabbit about 12 pixels tall (replace work/attack with: nibbling, sitting up) |
| `11-wolf.png` | a grey wolf (replace work with: eating head down; keep attack as a bite lunge) |

### 12. `12-dragon.png` (16:9)
```
Isometric pixel art creature sheet, same style as the attached references, for a medieval fantasy simulation.
A large green dragon with real dragon anatomy: a heavy four-legged body like a huge armoured lizard, a long S-curved neck,
a horned head with a strong jaw, a long tapering tail as long as the body, and two large bat-like wings with clear finger bones.
Natural proportions: the neck about as long as the body, the tail longer than the neck, the folded wings reaching past the hips,
thick muscular legs with claws. Not cute, not chibi, no big head.
Two rows: top row facing down-right (front three-quarter view), bottom row facing up-right (back three-quarter view).
Each row, left to right: standing with wings folded, walking (legs mid-stride), breathing fire with wings half open.
Leave plenty of magenta space around each pose so wings and tail do not touch the next frame.
Crisp pixel art scaled up nearest-neighbor, flat magenta #FF00FF background, no text, no ground.
```
Attach: `0-overview-pair.png`, `05-villager.png`, `11-wolf.png`.

### 12b. `12b-dragon.png` (redo, 2026-12-08)
The first dragon (`12-dragon.png`) is drawn side-on, so its "back" frames still face right with the head turned. Its walk
frame is nearly the same as its idle frame, and its outline and shading differ from the villagers and the wolf. The owner
found it odd, showed red dragon pictures they like, then chose a wyvern ("เปลี่ยนมังกรให้เป็น Wyvern ดีกว่าเท่กว่า"):
two legs, and the wings are its arms. The simulation species stays the dragon; only its art changes (the importer reads
this file as the `dragon` sprites).

Then the owner showed the look they want (2026-12-08, "อยากได้สไตแบบนี้"): dragon study sheets in a realistic,
natural-history style. What to take from them, as style only (they are someone else's characters: never copy a design,
a name, a marking, a saddle or a harness):
- a believable animal, an apex predator: lean and muscular, heavy armour scales, not a fairy-tale or cartoon dragon;
- a wyvern: two hind legs, the wings are the arms; on the ground it walks on its hind legs and folded wing wrists;
- a long angular head like a crocodile crossed with a bird of prey, with a crown of horns, brow spikes and many teeth;
- a ridge of spines from the head down the back to the tail, paler plated belly scales;
- huge leathery wings with visible veins, bony fingers and a ragged trailing edge;
- a long muscular reptilian tail tapering smoothly to a simple pointed tip (NO bladed spade or arrowhead);
- deep red scales with golden horns and spine tips (the owner's red references and the red sheet agree).

The owner kept only two sheets as the reference ("แค่นี้พอ"): the red one with its wings spread and the bronze one that
walks on its wings. A third, dark blue sketch was dropped: do not use it.

The owner then said a dragon or a wyvern is fine ("มังกรหรือไวเวิร์นก็ได้"): the style matters more than the leg count.
Last, the owner settled it: a dragon built like a real biological tetrapod — two hind legs and two wings as its forelimbs
(no separate front legs or arms, as no real vertebrate has six limbs), and it breathes fire. The game keeps calling it a
dragon. The tapering tail (no spade) was first written in by Antigravity; the owner confirmed it later the same day
("อยากให้เป็นแบบเรียว").

At game size the dragon is about 60 px tall, so the pixel art can only keep the silhouette and the main colours: the
wing-walking pose, the spiked head, the tapering tail, the red and gold. Paste this message into Antigravity:

> Generate ONE image only. Do not edit any code, docs, settings or git; do not commit; do not run builds.
> Save it as PNG named exactly `12b-dragon.png` into `Assets/Source/iso-art-2026-12-08/`. Do not touch any other file.
> Attach 3 references: the owner's red dragon study sheet (wings spread, red with gold horns), the owner's bronze dragon
> study sheet (the one walking on its wings at the bottom), and our own `Assets/Source/iso-art-2026-12-08/11-wolf.png`.
> The two study sheets are style and anatomy references only: make an original creature, do not copy them, no saddle,
> no harness, no rider, no text.
> When done, reply with the file name and the image tool/model used.

```
Isometric 2:1 pixel art creature sheet for a medieval fantasy village simulation, in the same pixel density, outline
weight and three-quarter isometric view as the attached wolf, light from the upper left.
An original fire-breathing RED DRAGON drawn like a real biological apex predator from a natural-history study, NOT a cartoon:
deep red overlapping armour scales shading to dark crimson, golden highlights on the swept-back horns and dorsal spine ridge,
paler cream-red plated belly scales, long angular crocodilian-raptor head with sharp teeth and amber eyes, long powerful neck.
STRICT FOUR-LIMB TETRAPOD ANATOMY (2 hind legs + 2 wings ONLY — ZERO separate front legs or arms):
- Only TWO thick muscular hind legs with talons, and TWO huge bat-like leathery wings as its forelimbs (dark red membranes,
  visible veins, long bony fingers, ragged trailing edge, one hooked claw at each wing wrist).
- On the ground it stands and stalks like a pterosaur or bat: weight supported on its TWO hind legs and the folded wing
  wrists/knuckles touching the ground (the wing arms connect directly from the shoulders to the ground; NO separate front legs).
- When rearing up to breathe fire, it stands ONLY on its TWO hind legs with its TWO huge wings spread wide and high, chest
  completely bare of any front arms or extra legs.
NATURAL TAPERING REPTILIAN TAIL: a long, thick, muscular scaly tail tapering smoothly to a simple pointed tip with dorsal
spines — NO spade, NO arrowhead, NO diamond blade, NO metal tip on the tail.
TRUE isometric three-quarter views like the attached wolf, not a side view:
top row facing DOWN-RIGHT toward the viewer (chest, face and right flank visible, tail trailing up-left behind it);
bottom row facing UP-RIGHT away from the viewer (back, dorsal spine ridge, folded wings from behind and back of head visible,
tail curving toward the lower left).
Each row, left to right, 6 frames: standing upright, walk 1, walk 2, walk 3, walk 4, breathing fire forward.
Every frame in row 2 (including frame 1) is upright facing UP-RIGHT (no lying down). The 4 walk frames in both rows show
clearly distinct alternating hind-leg and wing-wrist stride poses with the body level.
Make each dragon slightly smaller on the 16:9 canvas so there is a WIDE, completely clean #FF00FF magenta gap between every
adjacent frame (NO tails, noses, or wing tips touching) and a clean magenta margin around all edges so the bright
yellow-orange fire jet fits completely inside the canvas without clipping.
Crisp pixel art scaled up 4x nearest-neighbor, flat solid magenta #FF00FF background, no text, no ground, no shadow, no saddle, no harness.
```

### 12c. `12c-dragon.png` (redraw of 12b, 2026-12-08)
12b keeps the right design but its top row is side-on, its five walk frames are nearly the same, and it is smooth
painting rather than pixels on a grid. 12c redraws it from 12b. Paste this message into Antigravity:

> Generate ONE image only. Do not edit any code, docs, settings or git; do not commit; do not run builds.
> Save it as PNG named exactly `12c-dragon.png` into `Assets/Source/iso-art-2026-12-08/`. Do not touch any other file.
> Attach 3 references: `Assets/Source/iso-art-2026-12-08/12b-dragon.png` (the design to keep),
> `Assets/Source/iso-art-2026-12-08/11-wolf.png` (pixel size and isometric view to match),
> and the owner's red dragon study sheet (style only; make an original creature, do not copy it).
> No saddle, no harness, no rider, no text.
> When done, reply with the file name and the image tool/model used.

```
Redraw the attached red dragon (12b) as a clean isometric pixel-art sprite sheet. Keep its design exactly:
deep red armoured scales, gold horns and spine tips, cream belly plates, a crocodile-raptor head, two hind legs,
the wings are its forelimbs (no separate front legs), a long tail tapering to a plain point. Fix four things:

1. TRUE PIXEL ART: draw each dragon small, about 64 pixels tall when standing, with a limited palette of about
16 colours and 1-pixel dark outlines like the attached wolf, then enlarge the whole sheet exactly 4x with
nearest-neighbour so every art pixel is a sharp 4x4 square. No smooth shading, no gradients, no anti-aliased
edges, no painterly detail.
2. TOP ROW faces DOWN-RIGHT, toward the viewer, in the same three-quarter isometric view as the attached wolf:
we see its face, chest and right side, the near wing in front, the tail trailing back toward the upper left.
NOT a side view.
3. BOTTOM ROW faces UP-RIGHT, away from the viewer: we see its back, the spine ridge, the folded wings from
behind and the back of the head; the tail curls toward the lower left.
4. A REAL WALK CYCLE. Each row, left to right, 6 frames:
(1) standing still;
(2) left hind leg forward, right wing wrist forward;
(3) feet passing under the body, body slightly raised;
(4) right hind leg forward, left wing wrist forward;
(5) passing again, body slightly raised;
(6) rearing on the hind legs, wings spread high, breathing a short fire jet forward.
Frames 2 to 5 must look clearly different from each other and from frame 1: the leg and wing-wrist
positions change visibly.

Layout: 2 rows x 6 frames on a 16:9 canvas, each frame in its own equal cell, a wide clean magenta gap between
frames (no tail, wing tip or fire touching a neighbour), the fire fully inside the canvas.
Light from the upper left. Flat solid magenta #FF00FF background, no ground, no shadow, no text.
```

### 13. `13-lying.png` (16:9, 2026-12-08)
There are no lying frames, so sleeping and dead people are drawn by turning the standing frame on its side. The owner
found that unreadable ("ทำไมคนมันเป็นแบบนั้น"). Paste this message into Antigravity:

> Generate ONE image only. Do not edit any code, docs, settings or git; do not commit; do not run builds.
> Save it as PNG named exactly `13-lying.png` into `Assets/Source/iso-art-2026-12-08/`. Do not touch any other file.
> Attach these 3 of our own images as references: `Assets/Source/iso-art-2026-12-08/05-villager.png`,
> `Assets/Source/iso-art-2026-12-08/06-guard.png`, `Assets/Source/iso-art-2026-12-08/07-demon.png`.
> When done, reply with the file name and the image tool/model used.

```
Isometric 2:1 pixel art character sheet for a medieval village simulation, exactly the same characters, pixel size,
outline and palette as the attached villager, guard and demon sheets, light from the upper left.
Three rows, one per character: top row the human villager, middle row the town guard, bottom row the demon villager.
Each row, left to right, 2 frames, all lying flat on the ground seen from the isometric three-quarter view, the body
along the diagonal from upper left (head) to lower right (feet), the same length as the character is tall standing:
1) asleep on a small straw bedroll, eyes closed, arms at the sides, a short blanket over the legs;
2) fallen and lying still on the bare ground, face up, arms loose; no blood, no gore.
Leave at least 12 pixels of magenta between frames.
Crisp pixel art scaled up 8x nearest-neighbor, flat solid magenta #FF00FF background, no text, no ground, no shadow.
```

---

## Batch 2 (2026-12-09): things the game shows with no picture yet
Carcasses (eaten by wolves, a source of fever) are not drawn at all; an abandoned town shows only a "(ruins)" label;
winter has no look of its own. Paste this message into Antigravity:

> Generate images only, three images, in order. Do not edit any code, docs, settings or git; do not commit; do not run builds.
> Use prompts 14, 15 and 16 in `docs/prompts/antigravity-isometric-art.md` (worktree `worktrees/ISO-claude`), one image per prompt.
> Attach as references exactly the 3 images listed under each prompt (our own sheets in `Assets/Source/iso-art-2026-12-08/`,
> style references in `Assets/Source/iso-reference-2026-12-08/`).
> If the server reports no capacity (503), wait and retry the same prompt later; do not change the prompt.
> Save each image as PNG named exactly as given into `Assets/Source/iso-art-2026-12-08/`. Do not touch any other file.
> When done, reply with the file names and the image tool/model used.

Rules for all three: the same pixel size, outline and palette as our sheets; light from the upper left; each item stands
directly on the magenta background with NO ground tile, NO base, NO grass patch, NO soil block and NO shadow (the lesson
of image 2b); wide clean magenta gaps between items; crisp pixel art scaled up nearest-neighbor; flat solid magenta
#FF00FF background; no text.

### 14. `14-carcasses.png` (16:9)
Attach: `08-sheep.png`, `09-deer.png`, `11-wolf.png` (ours).
```
Isometric 2:1 pixel art prop sheet for a medieval fantasy nature simulation, exactly the same pixel size, outline and
palette as the attached deer, sheep and wolf sheets, light from the upper left.
Animal remains lying on their side along the isometric diagonal, tasteful and readable, no blood pool, no splatter, no gore.
Top row, a large animal (deer size, brown hide), 3 stages: 1) freshly killed, whole, lying still, eyes closed;
2) half eaten: the hind half opened to show a few pale ribs, the head and forelegs whole; 3) bare bones: a skull with
small antlers, a curved rib cage and scattered leg bones, pale bone colour.
Bottom row, 3 more: 4) a small animal (rabbit size) freshly killed, whole; 5) small bones and a tuft of fur;
6) a dead sheep, whole, white wool.
Leave at least 16 pixels of magenta between items.
Flat solid magenta #FF00FF background, no ground, no shadow, no text.
```

### 15. `15-ruins.png` (16:9)
Attach: `03-houses.png`, `04-town.png` (ours), `0-overview-pair.png` (reference).
```
Isometric 2:1 pixel art building sheet for a medieval fantasy village simulation, exactly the same pixel size, outline,
palette and footprints as the attached house and town sheets, light from the upper left.
Abandoned and ruined versions of the attached buildings, years after the people left, each the same footprint and
facing as its intact version:
Top row: 1) the stone cottage with its thatched roof fallen in and a dark doorway; 2) the timber-framed house with the
slate roof half gone, bare roof beams and a broken shutter; 3) the stone house with the red tile roof collapsed, one
wall standing to half height.
Bottom row: 4) the town storehouse barn (2x2 footprint) with the roof caved in and the hay cart tipped over and rotting;
5) the stone well with the roof and bucket gone, stones fallen; 6) the market stall with a torn, faded awning.
Weeds, moss and small saplings grow from the rubble; no fire, no people, no animals.
Flat solid magenta #FF00FF background, no ground, no shadow, no text.
```

### 16. `16-winter.png` (16:9)
Attach: `02b-trees-rocks.png`, `03-houses.png` (ours), `0-overview-pair.png` (reference).
```
Isometric 2:1 pixel art prop and building sheet for a medieval fantasy village simulation, exactly the same pixel size,
outline, palette, shapes and sizes as the attached tree and house sheets, light from the upper left. Winter versions
of the same objects, same silhouettes:
Top row: 1) deciduous tree A bare, no leaves, a thin line of snow on the upper branches; 2) deciduous tree B bare with
snow; 3) the smaller deciduous tree C bare with snow; 4) pine tree A with snow resting on its branches; 5) pine tree B
with snow.
Bottom row: 6) the grey boulder cluster with snow caps; 7) the berry bush bare with snow; 8) the stone cottage with snow
on the thatched roof; 9) the timber-framed house with snow on the slate roof; 10) the stone house with snow on the red
tile roof. Snow is soft white with pale blue shading, lying only on top surfaces.
Leave at least 16 pixels of magenta between items.
Flat solid magenta #FF00FF background, no ground, no shadow, no text.
```

## Batch 3 (2026-12-09): autumn
Winter has its own look (16); autumn does not. With these the game can turn the leaves in autumn and lay down dry grass
and leaf litter. Claude Code sends this message to Antigravity itself (the owner asked it to, 2026-12-09):

> Generate one image only. Do not edit any code, docs, settings or git; do not commit; do not run builds. Use prompt 17 in
> `docs/prompts/antigravity-isometric-art.md` (worktree `worktrees/ISO-claude`). Attach as references exactly the 3 images
> listed under it (ours, in `Assets/Source/iso-art-2026-12-08/`). If the server reports no capacity (503), wait and retry
> the same prompt later; do not change the prompt. Save the image as PNG named exactly `17-autumn.png` into
> `Assets/Source/iso-art-2026-12-08/`. Do not touch any other file. When done, reply with the file name and the image
> tool/model used.

### 17. `17-autumn.png` (16:9)
Attach: `02b-trees-rocks.png`, `01-terrain.png`, `16-winter.png` (ours).
```
Isometric 2:1 pixel art sheet for a medieval fantasy village simulation, exactly the same pixel size, outline, palette,
shapes and sizes as the attached tree, terrain and winter sheets, light from the upper left. Autumn versions of the same
objects, same silhouettes:
Top row, standing props, each directly on the magenta background with NO ground tile, NO base and NO shadow:
1) deciduous tree A in full autumn colour, warm orange and gold leaves; 2) deciduous tree B, deep red and rust leaves;
3) the smaller deciduous tree C, bright yellow leaves; 4) deciduous tree A late in autumn, half bare, a few brown leaves
left; 5) the berry bush with rust-red leaves and a few dark berries.
Bottom row, four flat diamond floor tiles exactly like the attached terrain tiles (same diamond size and edge):
6) grass A in autumn, dry yellow-green; 7) grass B in autumn with a few fallen orange leaves; 8) forest floor covered in
brown and orange leaf litter; 9) farmland after the harvest, pale straw stubble in rows.
Leave at least 16 pixels of magenta between items.
Flat solid magenta #FF00FF background, no text.
```

## Batch 4 (2026-12-09): children and young animals
Every young creature is drawn as an adult today: a town of 150 looks like 150 grown-ups, and a two-day-old wolf pup looks
like a full wolf. The renderer already reads each person's details (cached) to pick the guard sprite; it can read the life
stage the same way and draw these young sprites until the creature grows up. Claude Code sends this message to
Antigravity itself (the owner allows it, 2026-12-09):

> Generate images only, three images, in order. Do not edit any code, docs, settings or git; do not commit; do not run builds.
> Use prompts 18, 19 and 20 in `docs/prompts/antigravity-isometric-art.md` (worktree `worktrees/ISO-claude`), one image per prompt.
> Attach as references exactly the images listed under each prompt (ours, in `Assets/Source/iso-art-2026-12-08/`).
> If the server reports no capacity (503), wait and retry the same prompt later; do not change the prompt.
> Save each image as PNG named exactly as given into `Assets/Source/iso-art-2026-12-08/`. Do not touch any other file.
> When done, reply with the file names and the image tool/model used.

The frames follow the adult sheets' column order (idle, walk 1-4, then the species' own frames), so the importer can reuse
the adult column mapping. Children get no work or attack frames: they do neither.

### 18. `18-children.png` (16:9)
Attach: `05-villager.png`, `07-demon.png`, `13-lying.png` (ours).
```
Isometric 2:1 pixel art character sheet for a medieval village simulation, exactly the same pixel size, outline and
palette as the attached villager, demon and lying sheets, light from the upper left.
Two children about 7 years old with child proportions (a larger head, shorter arms and legs, about two thirds of an
adult's height): a human child in a short plain tunic, and a demon child with tiny horn nubs, a short thin tail and
faintly glowing eyes.
Five rows, frames evenly spaced, feet on the same baseline in every standing frame:
Row 1, the human child facing down-right (front three-quarter view): idle, walk 1, walk 2, walk 3, walk 4.
Row 2, the human child facing up-right (back three-quarter view): idle, walk 1, walk 2, walk 3, walk 4.
Row 3, the demon child facing down-right: idle, walk 1, walk 2, walk 3, walk 4.
Row 4, the demon child facing up-right: idle, walk 1, walk 2, walk 3, walk 4.
Row 5, lying flat along the isometric diagonal with the head at the upper left, like the attached lying sheet: the human
child asleep on a small straw bedroll; the human child lying curled up on the bare ground, eyes closed; the demon child
asleep on a small straw bedroll; the demon child lying curled up on the bare ground, eyes closed.
Leave at least 12 pixels of magenta between frames.
Crisp pixel art scaled up 8x nearest-neighbor, flat solid magenta #FF00FF background, no text, no ground, no shadow.
```

### 19. `19-lamb-fawn.png` (16:9)
Attach: `08-sheep.png`, `09-deer.png` (ours).
```
Isometric 2:1 pixel art animal sheet for a medieval fantasy nature simulation, exactly the same pixel size, outline and
palette as the attached sheep and deer sheets, light from the upper left.
Two young animals with young proportions (a larger head, long thin legs, a short body, about half the adult's size):
a lamb with soft white wool, and a brown fawn with pale spots on its back.
Four rows, frames evenly spaced, feet on the same baseline in every standing frame:
Row 1, the lamb facing down-right (front three-quarter view): idle, walk 1, walk 2, walk 3, walk 4, grazing head down,
lying asleep.
Row 2, the lamb facing up-right (back three-quarter view): the same 7 frames.
Row 3, the fawn facing down-right: idle, walk 1, walk 2, walk 3, walk 4, grazing head down, alert head up.
Row 4, the fawn facing up-right: the same 7 frames.
Leave at least 12 pixels of magenta between frames.
Crisp pixel art scaled up 8x nearest-neighbor, flat solid magenta #FF00FF background, no text, no ground, no shadow.
```

### 20. `20-pup-kit.png` (16:9)
Attach: `11-wolf.png`, `10-rabbit.png` (ours).
```
Isometric 2:1 pixel art animal sheet for a medieval fantasy nature simulation, exactly the same pixel size, outline and
palette as the attached wolf and rabbit sheets, light from the upper left.
Two young animals with young proportions (a larger head, a short round body, about half the adult's size): a grey wolf
pup with fluffy fur and big paws, and a tiny brown rabbit kit with big ears.
Four rows, frames evenly spaced, feet on the same baseline in every standing frame:
Row 1, the wolf pup facing down-right (front three-quarter view): idle, walk 1, walk 2, walk 3, walk 4, eating head
down, a playful pounce.
Row 2, the wolf pup facing up-right (back three-quarter view): the same 7 frames.
Row 3, the rabbit kit facing down-right: idle, walk 1, walk 2, walk 3, walk 4, nibbling, sitting up.
Row 4, the rabbit kit facing up-right: the same 7 frames.
Leave at least 12 pixels of magenta between frames.
Crisp pixel art scaled up 8x nearest-neighbor, flat solid magenta #FF00FF background, no text, no ground, no shadow.
```

### 19b. `19b-lamb-fawn-back.png` (redo of 19's back rows, 2026-12-09)
Batch 4 arrived on 2026-12-09. 18 and 20 are as asked. In 19 the front rows are good (some frames face down-left; the
importer mirrors those), but the lamb's "back" row shows its face in every frame, and the fawn's back row faces the
viewer in its idle, grazing and alert frames. Neither has a usable view from behind, and a front frame cannot be
mirrored into one. 19b redraws only the two back rows. Claude Code sends this message to Antigravity itself:

> Generate ONE image only. Do not edit any code, docs, settings or git; do not commit; do not run builds.
> Use prompt 19b in `docs/prompts/antigravity-isometric-art.md` (worktree `worktrees/ISO-claude`).
> Attach 3 references from `Assets/Source/iso-art-2026-12-08/`: `19-lamb-fawn.png` (the lamb and fawn to keep),
> `08-sheep.png` and `09-deer.png` (what a view from behind looks like).
> If the server reports no capacity (503), wait and retry the same prompt later; do not change the prompt.
> Save it as PNG named exactly `19b-lamb-fawn-back.png` into `Assets/Source/iso-art-2026-12-08/`. Do not touch any other file.
> When done, reply with the file name and the image tool/model used.

```
Redraw only the BACK views of the attached lamb and fawn (19-lamb-fawn): the same pixel size, outline, palette and
young proportions, light from the upper left. Both animals face UP-RIGHT, AWAY from the viewer, in a three-quarter
isometric view from behind, like the back rows of the attached adult sheep and deer sheets: the rump and the short tail
are nearest to us at the lower left, then the back, then the back of the head and the ears at the upper right. The face,
eyes and nose are hidden behind the head: no frame shows the face.
Two rows, frames evenly spaced, feet on the same baseline in every standing frame:
Row 1, the lamb from behind: idle, walk 1, walk 2, walk 3, walk 4, grazing with the head down, lying asleep.
Row 2, the fawn from behind: idle, walk 1, walk 2, walk 3, walk 4, grazing with the head down, alert with the head up.
Every animal in both rows faces up-right; none faces left or toward the viewer.
Leave at least 12 pixels of magenta between frames.
Crisp pixel art scaled up 8x nearest-neighbor, flat solid magenta #FF00FF background, no text, no ground, no shadow.
```

## Batch 5 (2026-12-09): the tamed wolf
A tamed wolf is drawn exactly like a wild one, so on the map a player cannot tell a village's wolves from the pack that
hunts it; only the inspector says "tamed by". The renderer can read `TamedTo` from the cached details (as `IsGuard`
reads the job) and draw this sheet instead. Same size as the wolf (10 px). The owner chose it on 2026-12-09; Claude Code
sends this message to Antigravity itself:

> Generate ONE image only. Do not edit any code, docs, settings or git; do not commit; do not run builds.
> Use prompt 21 in `docs/prompts/antigravity-isometric-art.md` (worktree `worktrees/ISO-claude`).
> Attach as reference exactly `Assets/Source/iso-art-2026-12-08/11-wolf.png` (ours).
> If the server reports no capacity (503), wait and retry the same prompt later; do not change the prompt.
> Save it as PNG named exactly `21-tame-wolf.png` into `Assets/Source/iso-art-2026-12-08/`. Do not touch any other file.
> When done, reply with the file name and the image tool/model used.

The collar is drawn thick and bright on purpose: the importer shrinks the wolf to 10 px, where a thin dark collar
disappears.

### 21. `21-tame-wolf.png` (16:9)
Attach: `11-wolf.png` (ours).
```
Isometric 2:1 pixel art animal sheet for a medieval fantasy village simulation, exactly the same pixel size, outline,
palette and grey wolf as the attached wolf sheet, light from the upper left.
The same grey wolf, now tamed by a village: it wears a thick bright red leather collar around its neck, about as wide
as its eye, clearly visible in every frame from the front and from behind. Nothing else changes: no harness, no saddle,
no lead, no bell, no text.
Two rows, frames evenly spaced, feet on the same baseline in every standing frame:
Row 1, the tamed wolf facing down-right (front three-quarter view: we see its face, chest and the collar's front):
idle, walk 1, walk 2, walk 3, walk 4, eating with the head down, attacking (lunging forward with open jaws).
Row 2, the tamed wolf facing up-right (back three-quarter view: we see its back, the back of its head and the
collar's back, not its face): the same 7 frames.
Every wolf in row 1 faces down-right and every wolf in row 2 faces up-right; none faces left.
Leave at least 12 pixels of magenta between frames.
Crisp pixel art scaled up 8x nearest-neighbor, flat solid magenta #FF00FF background, no text, no ground, no shadow.
```

## Batch 6 (2026-12-09): drawn at true size, nothing resized
The owner decided on 2026-12-09 that sprites keep the detail Antigravity draws: the importer neither shrinks nor
enlarges them, only the sizes differ between things. So each thing must be drawn at its true size against a person, on
the same pixel grid as `05-villager.png` (the villager is about 58 art pixels tall). Measured in the sheets so far
(art pixels): rabbit 24-52 (should be about 14 with the ears up), kit 17-30 (about 7), children 23 (about 39),
guard 38-49 (about 58). Lamb, pup, wolf and sheep are close enough. The dragon, houses and trees wait for the owner's
choice of world scale. One image per message, in this order; Claude Code sends the messages itself:

> Generate ONE image only. Do not edit any code, docs, settings or git; do not commit; do not run builds.
> Use prompt N in `docs/prompts/antigravity-isometric-art.md` (worktree `worktrees/ISO-claude`).
> Attach as reference exactly the files listed under that prompt (ours, in `Assets/Source/iso-art-2026-12-08/`).
> If the server reports no capacity (503), wait and retry the same prompt later; do not change the prompt.
> Save it as PNG named exactly as the prompt's heading into `Assets/Source/iso-art-2026-12-08/`. Do not touch any other file.
> When done, reply with the file name and the image tool/model used.

### 22. `22-rabbit-true-size.png` (16:9)
Attach: `05-villager.png` (size and pixel reference), `10-rabbit.png` (the rabbit's look).
```
Isometric 2:1 pixel art animal sheet for a medieval fantasy village simulation, exactly the same pixel size, outline,
palette and style as the attached sheets, light from the upper left.
True size matters most. On the far left, draw the villager from the attached villager sheet standing idle and facing
down-right, exactly as tall as in that sheet: he is the size reference. Draw every rabbit at its true size next to him,
on the same pixel grid: an adult brown rabbit sitting with its ears up is about a quarter of his height, and a baby
rabbit (kit) about half the adult's height. Do not enlarge the rabbits to make them clearer: small is correct.
To the right of the villager, four rows of rabbits, frames evenly spaced, feet on the same baseline in each row:
Row 1, the adult rabbit facing down-right (front three-quarter view): idle, hop 1, hop 2, hop 3, hop 4, nibbling with
the head down, sitting up alert.
Row 2, the adult rabbit facing up-right (back three-quarter view: we see its back and white tail, not its face): the
same 7 frames.
Row 3, the kit facing down-right: the same 7 frames.
Row 4, the kit facing up-right (back view): the same 7 frames.
Every rabbit in rows 1 and 3 faces down-right and every rabbit in rows 2 and 4 faces up-right; none faces left.
Leave at least 8 pixels of magenta between frames and between rows.
Crisp pixel art scaled up 8x nearest-neighbor, flat solid magenta #FF00FF background, no text, no ground, no shadow.
```

### 23. `23-child-true-size.png` (16:9)
Attach: `05-villager.png` (size and pixel reference), `18-children.png` (the children's look).
```
Isometric 2:1 pixel art character sheet for a medieval fantasy village simulation, exactly the same pixel size,
outline, palette and style as the attached sheets, light from the upper left.
True size matters most. On the far left, draw the villager from the attached villager sheet standing idle and facing
down-right, exactly as tall as in that sheet: he is the size reference. The human child (about 7 years old, the same
child as in the attached children sheet) is about two thirds of his height, on the same pixel grid. Do not draw the
child smaller than that.
To the right of the villager, three rows, frames evenly spaced, feet on the same baseline in each row:
Row 1, the child facing down-right (front three-quarter view): idle, walk 1, walk 2, walk 3, walk 4.
Row 2, the child facing up-right (back three-quarter view: we see the back of the head, not the face): the same 5 frames.
Row 3, the child lying asleep on its side: one with the head to the left, one with the head to the right.
Leave at least 8 pixels of magenta between frames and between rows.
Crisp pixel art scaled up 8x nearest-neighbor, flat solid magenta #FF00FF background, no text, no ground, no shadow.
```

### 24. `24-demon-child-true-size.png` (16:9)
Attach: `05-villager.png`, `07-demon.png`, `18-children.png`.
Prompt 23 with "The human child" replaced by "The demon child (small horns, a thin tail, faintly glowing eyes, the
same demon child as in the attached children sheet)".

### 25. `25-guard-true-size.png` (16:9)
Attach: `05-villager.png` (size and pixel reference), `06-guard.png` (the guard's look).
```
Isometric pixel art character sheet, exactly the same pixel size, outline, palette and style as the attached sheets,
for a medieval village simulation. The same town guard as in the attached guard sheet (tunic, leather armour, spear,
round shield), exactly as tall as the villager in the attached villager sheet: a grown man, not smaller.
Two rows: top row facing down-right (front three-quarter view), bottom row facing up-right (back three-quarter view).
Each row, left to right: idle, walk 1, walk 2, walk 3, walk 4, standing guard with the spear upright, attacking with
the spear.
Feet on the same baseline in every frame, frames evenly spaced with magenta gaps.
Crisp pixel art scaled up 8x nearest-neighbor, flat magenta #FF00FF background, no text.
```

## Batch 7 (2026-12-09): guards with a bow or a crossbow
The owner asked on 2026-12-09 for guards that carry a bow or a crossbow. The simulation has no such weapons yet (guards
fight with the spear; only casters have a ranged spell, Firebolt), so these sheets wait for a ranged-weapon task. Sent
the same way as batch 6, one image per message. `25-guard-true-size.png` has darker magenta lines around each frame;
the importer keys them out, but the prompts below ask for none.

### 26. `26-archer-guard-true-size.png` (16:9)
Attach: `05-villager.png` (size and pixel reference), `25-guard-true-size.png` (the guard's look and size).
```
Isometric pixel art character sheet, exactly the same pixel size, outline, palette and style as the attached sheets,
for a medieval village simulation. The same town guard as in the attached guard sheet (helmet, tunic, leather armour),
exactly as tall as that guard, now an archer: a wooden longbow instead of the spear and shield, a quiver of arrows on
his back.
Two rows: top row facing down-right (front three-quarter view), bottom row facing up-right (back three-quarter view).
Each row, left to right: idle, walk 1, walk 2, walk 3, walk 4, drawing the bow with an arrow nocked, the moment after
release (string forward, arrow gone).
Feet on the same baseline in every frame, frames evenly spaced with magenta gaps, no frame borders or grid lines.
Crisp pixel art scaled up 8x nearest-neighbor, flat magenta #FF00FF background, no text.
```

### 27. `27-crossbow-guard-true-size.png` (16:9)
Attach: `05-villager.png` (size and pixel reference), `25-guard-true-size.png` (the guard's look and size).
```
Isometric pixel art character sheet, exactly the same pixel size, outline, palette and style as the attached sheets,
for a medieval village simulation. The same town guard as in the attached guard sheet (helmet, tunic, leather armour,
round shield on his back), exactly as tall as that guard, now a crossbowman: a wooden crossbow instead of the spear,
a bolt case at his belt.
Two rows: top row facing down-right (front three-quarter view), bottom row facing up-right (back three-quarter view).
Each row, left to right: idle, walk 1, walk 2, walk 3, walk 4, aiming the loaded crossbow at the shoulder, the moment
after the shot, reloading (foot in the stirrup, pulling the string back).
Feet on the same baseline in every frame, frames evenly spaced with magenta gaps, no frame borders or grid lines.
Crisp pixel art scaled up 8x nearest-neighbor, flat magenta #FF00FF background, no text.
```

## Batch 8 (2026-12-09): real proportions for big things
The owner chose real proportions for everything ("เอาตามสัดส่วนจริงเลย"). The dragon, houses, trees and ground are
drawn at true size against the ~58 px person (about 34 px per metre). Targets from the real-size table above: dragon
221 px tall and 544 px nose to tail; cottage 204 px wide; storehouse 408 px; deciduous tree 340 px tall; pine 408 px;
well 102 px; ground cell 204 x 102 px.

Antigravity's image tool returns 1344 x 756 images; it saves JPEG output converted to PNG. One true-size dragon
therefore fills a whole image. Each big sheet carries a small reference villager at true scale, and the importer
samples the sheet so that he comes out 58 px tall. The pixel art is enlarged 3x, so one art pixel lands at about
1.5 px, like the villager sheet.

Prompt 28 is a single-pose test: can the tool draw a big creature at true size with fine pixels? The rest of the
batch follows from its result.

### 28. `28-dragon-true-size-idle.png` (16:9)
Attach: `12c-dragon.png` (the dragon's design), `05-villager.png` (the person, for size).
```
Isometric pixel art, ONE large creature on a 16:9 canvas, for a medieval village simulation. The red dragon from the
attached dragon sheet, keeping its design exactly: deep red armoured scales, gold horns and spine tips, cream belly
plates, a crocodile-raptor head, two hind legs, the wings are its forelimbs (no separate front legs), a long tail
tapering to a plain point.
TRUE SIZE: beside its feet stands the villager from the attached villager sheet, idle, facing down-right, as a size
reference. The dragon stands 3.8 times as tall as the villager (6.5 m against 1.7 m) and is 9.4 times his height from
nose to tail tip (16 m). The dragon is huge next to him: do not shrink it to make room; it fills most of the canvas
width.
Pose: standing still, wings folded, facing DOWN-RIGHT toward the viewer in the same three-quarter isometric view as
the attached sheets: we see its face, chest and right side; the tail trails back toward the upper left.
Pixel art: limited palette of about 16 colours, 1-pixel dark outlines, drawn so the villager is about 40 art pixels
tall, then the whole image enlarged exactly 3x with nearest-neighbour so every art pixel is a sharp 3x3 square. No
smooth shading, no gradients, no anti-aliased edges.
A clear magenta margin around the dragon and the villager; nothing touches the canvas edge.
Light from the upper left. Flat solid magenta #FF00FF background, no ground, no shadow, no text.
```

Result of 28 (checked 2026-12-09): it works. The dragon is 4.1 times the villager's height (3.8 asked). Imported with
the reference villager at 58 px (grid 481 x 271 for this sheet), the dragon is 237 px tall and 332 px wide, and the
pixel detail holds. One pose fills one image, so the dragon's poses come one image each, with 28 attached as the
design to keep.

### 29. `29-dragon-true-size-idle-back.png` (16:9)
Attach: `28-dragon-true-size-idle.png` (the design and size to keep exactly), `05-villager.png` (the person, for size).
```
Isometric pixel art, ONE large creature on a 16:9 canvas, for a medieval village simulation. The same red dragon as in
the attached true-size dragon image, at exactly the same size and pixel scale, with the same villager beside its feet
at the same size as there. Keep the dragon's design exactly: deep red armoured scales, gold horns and spine tips, cream
belly plates, a crocodile-raptor head, two hind legs, the wings are its forelimbs (no separate front legs), a long tail
tapering to a plain point.
Pose: standing still, wings folded, now facing UP-RIGHT, away from the viewer, in three-quarter isometric view: we see
its back, the spine ridge, the folded wings from behind and the back of the head; the tail trails toward the lower
left. The villager stands idle beside its feet, also facing up-right (seen from behind).
Same pixel art as the attached image: limited palette, 1-pixel dark outlines, every art pixel a sharp 3x3 square, no
smooth shading, no gradients, no anti-aliased edges.
A clear magenta margin around the dragon and the villager; nothing touches the canvas edge.
Light from the upper left. Flat solid magenta #FF00FF background, no ground, no shadow, no text.
```

Result of 29 (2026-12-09): the dragon is right, at the same size as in 28, and faces up-right. But the villager stands
against the dragon's wing claw and covers part of it. The importer cannot cut him out without leaving a hole, so 29b
redraws it with the villager standing apart.

### 29b. `29b-dragon-true-size-idle-back.png` (16:9)
Attach: `28-dragon-true-size-idle.png` (the design and size to keep exactly), `12c-dragon.png` (its bottom row is the
back view wanted), `05-villager.png` (the person, for size).
```
Isometric pixel art, ONE large creature on a 16:9 canvas, for a medieval village simulation. The same red dragon as in
the attached true-size dragon image, at exactly the same size and pixel scale. Keep its design exactly: deep red
armoured scales, gold horns and spine tips, cream belly plates, a crocodile-raptor head, two hind legs, the wings are
its forelimbs (no separate front legs), a long tail tapering to a plain point.
Pose: standing still, wings folded, facing UP-RIGHT, away from the viewer, like the bottom row of the attached 12c
sheet: its body runs diagonally from the tail at the lower left to the head at the upper right; we see its back, the
spine ridge and the folded wings from behind; no belly plates show.
The villager from the attached villager sheet stands idle, seen from behind (facing up-right), at the same size as in
the attached true-size dragon image, STANDING APART from the dragon: a clear magenta gap at least as wide as he is
between him and every part of the dragon. He must not touch or overlap the dragon.
Same pixel art as the attached true-size image: limited palette, 1-pixel dark outlines, every art pixel a sharp 3x3
square, no smooth shading, no gradients, no anti-aliased edges.
A clear magenta margin around the dragon and the villager; nothing touches the canvas edge.
Light from the upper left. Flat solid magenta #FF00FF background, no ground, no shadow, no text.
```

Result of 29b (2026-12-09): good. The dragon faces up-right with its back to the viewer, like 12c's bottom row. It is
3.9 villager heights tall, and the villager (164 px; 162 in 28) stands apart. 28 and 29b give the idle pose in both
facings at one scale; use grid 481 x 271 for both.

### 30. `30-cottage-true-size.png` (16:9)
Attach: `03-houses.png` (the cottage's design, top left), `05-villager.png` (the person), `28-dragon-true-size-idle.png`
(the villager's size and pixel scale on a true-size sheet).
Target: a 6 m footprint is 204 px across and the ridge 5.5 m high, so the cottage's box is about 3.5 x 5 villager
heights. The villager is drawn a little smaller in the image than on the dragon sheets so that the cottage fits the
canvas height.
```
Isometric 2:1 pixel art, ONE building on a 16:9 canvas, for a medieval village simulation. The stone cottage with the
brown thatched roof from the top left of the attached houses sheet, keeping its design: stone walls, timber gable,
wooden door, small window, thick thatched roof. Draw it at TRUE SIZE next to a person.
Beside it stands the villager from the attached villager sheet, idle, facing down-right, STANDING APART from the cottage
with a clear magenta gap.
True size: the cottage sits on a square footprint 6 m on a side, 3.5 times the villager's height across. Its walls
reach 1.5 times his height at the eaves, and the roof ridge 3.2 times his height. The door is a little taller than him.
The cottage and the villager together fill most of the canvas height.
View: the same 2:1 isometric three-quarter view as the attached sheets. The front corner points toward the viewer, and
the door wall faces down-right. The walls stand directly on the background, with no ground patch.
Same pixel art as the attached true-size dragon image: limited palette, 1-pixel dark outlines, every art pixel a sharp
3x3 square, no smooth shading, no gradients, no anti-aliased edges.
A clear magenta margin around the cottage and the villager; nothing touches the canvas edge.
Light from the upper left. Flat solid magenta #FF00FF background, no shadow, no text.
```

Prompt 30 was sent at about 14:53 on 2026-12-09 and was not drawn. Antigravity's image quota ran out (HTTP 429
RESOURCE_EXHAUSTED; it said "your quota will reset after 2h12m44s"). Send 30 again after about 17:10. Antigravity
offered to retry by itself with `/schedule`; that was not used.

### Gemini web (2026-12-09): 30 sent there instead

While Antigravity's quota was out, the owner signed in to Gemini in the Claude app's built-in browser and asked for the
images to be made there, in the chat that already holds the dragon sheet 12c ("Pixel Art Dragon Sheet"). That browser
cannot attach files, so the prompts are text only. The chat's dragon sheet serves as the style reference. Gemini's
download is a full-size JPEG of 2752 x 1536 (2x its 1376 x 768 preview); it is converted to PNG for the art folder.

30, as sent to Gemini (one line; the image tool selected):
```
Create a NEW, separate image. Do not edit or reuse the dragon sheet above: use it only as the style reference for pixel
density, outline weight, palette and the three-quarter isometric view. Isometric 2:1 pixel art, ONE building on a wide 16:9
canvas, for the same medieval village simulation: a small stone cottage with a thick brown thatched roof, drawn at TRUE SIZE
next to a person. The cottage: walls of rough grey fieldstone, a timber-framed gable end with cream plaster between dark oak
beams, a plain wooden plank door, one small square window with a wooden frame, a thick brown thatched roof with a straight
ridge; a square footprint 6 m on a side. Beside it, STANDING APART with a clear magenta gap, stands one villager for scale: a
medieval peasant man with short brown hair, a brown tunic with a belt, light grey trousers and brown shoes, standing idle and
facing down-right. True size: the villager is 1.7 m tall. The cottage is 3.5 times his height across; its walls reach 1.5
times his height at the eaves, and the roof ridge is 3.2 times his height above the ground. The door is a little taller than
he is. Together the cottage and the villager fill most of the canvas height. View: classic 2:1 isometric three-quarter view
from above; the front corner of the cottage points toward the viewer and the door wall faces down-right. The walls stand
directly on the background: no ground patch, no grass, no path. Pixel art: limited palette of about 16 colours, 1-pixel dark
outlines, chunky pixels where every art pixel is a sharp 3x3 block of screen pixels, no smooth shading, no gradients, no
anti-aliased edges, no blur. Light from the upper left. Background: flat solid magenta #FF00FF around everything, with a
clear magenta margin so nothing touches the canvas edge. No shadow, no text, no frame.
```
Result `30-cottage-true-size.png` (from `Gemini_Generated_Image_th29kyth29kyth29.jpeg`): a fine cottage, clean magenta, the
villager apart on the right. Its art pixel is about 7.2 image px, so the villager (415 px) is 58 art px: the native grid is
the villager rule's grid (385 x 215). But the cottage is too small for him: 3.65 villager heights tall (true size is about
4.5-5 with the footprint) and its door is 0.8 of his height. At true size it would not fit the canvas at that pixel size, so
30b asks for finer pixels.

30b, sent in the same chat:
```
Redraw the cottage image above as a NEW image: the same cottage design and the same villager, but at TRUE SIZE. In the image
above the cottage is too small for the man: its door is shorter than he is. Real sizes: the man is 1.7 m tall. The cottage
door is 2 m tall, a little TALLER than the man. The stone walls are 2.5 m high at the eaves, 1.5 times the man's height. The
roof ridge is 5.5 m above the ground, 3.2 times the man's height. The footprint is a 6 m square, 3.5 times the man's height
across. To make it fit, draw everything with finer pixels: every art pixel a sharp 2x2 block of screen pixels, the man about
58 art pixels tall, and let the cottage fill most of the canvas height. Keep everything else: a wide 16:9 canvas; classic
2:1 isometric three-quarter view from above, the front corner toward the viewer and the door wall facing down-right; the man
standing apart to the right of the cottage with a clear magenta gap, idle, facing down-right; 1-pixel dark outlines, limited
palette, no smooth shading, no gradients, no anti-aliased edges; light from the upper left; flat solid magenta #FF00FF
background with a clear magenta margin so nothing touches the canvas edge; no ground patch, no shadow, no text.
```

Result of 30b (2026-12-09), `30b-cottage-true-size.png` (from `Gemini_Generated_Image_5dun6j5dun6j5dun.jpeg`): good.
The chat held several cottage takes after 30b; each was measured in the page first and only the one closest to true size
was downloaded (in the others the cottage is 3.1-3.6 villager heights tall). Against the villager (343 px in the
2752 x 1536 file) the door is about 1.1 times his height (2 m asked: 1.2), the stone walls reach 1.15-1.3 times his height
under the thatch (1.5 asked) and the gable peak about 2.6 times his height above the middle of its wall (3.2 asked). So
the door is right and the walls and roof are 10-20% lower than asked, which is still the size of a real small cottage;
accepted. The art pixel is about 5.75 file px, not the 2 x 2 asked, so the villager is about 60 art px: the villager rule
gives grid 465 x 260, the measured pixel period 479 x 267 (3% apart).

### 31. `31-oak-true-size.png` (9:16, Gemini)
Sent in the same Gemini chat with the image tool and the 9:16 aspect chosen in its "สัดส่วนภาพ" menu: a true-size tree is
about 6 villager heights tall and does not fit a 16:9 image at the villager's pixel size.
```
Create a NEW, separate image. Use the cottage image above (the one with the half-timbered gable and the villager on the
right) as the style and scale reference: the same pixel art style, the same art pixel size and the same villager at the
same size. Draw ONE broadleaf deciduous tree, a big old oak in full summer leaf, at TRUE SIZE beside the villager, on a
tall portrait 9:16 canvas (taller than wide). True size: the villager is 1.7 m tall; the tree is 10 m tall from the
base of the trunk to the top of the crown, about 6 times his height; the crown is about 8 m across, about 4.5 times his
height; the trunk is about 0.8 m thick at the base with a few roots showing. The villager stands apart to the lower
right of the trunk with a clear magenta gap, idle, facing down-right: the same peasant man as before, short brown hair,
brown belted tunic, light grey trousers, brown shoes. View: the same classic 2:1 isometric three-quarter view from
above as the cottage. The tree stands directly on the background: no ground patch, no grass, no soil block, no shadow.
Pixel art: 1-pixel dark outlines, limited palette, the leaves drawn as chunky clumps of pixels lit from the upper left,
no smooth shading, no gradients, no anti-aliased edges, no blur. Background: flat solid magenta #FF00FF around
everything, with a clear magenta margin so nothing touches the canvas edge. No text, no frame.
```
Result of 31 (2026-12-09), `31-oak-true-size.png` (from `Gemini_Generated_Image_p55fxtp55fxtp55f.jpeg`, 1536 x 2752).
Gemini first answered in text that it could not make an image that turn, then reported an error; a short "try again"
message produced it. A fine summer oak with roots, lit from the upper left, the villager apart at the lower right. The
tree is 5.4 villager heights tall (2235 px against his 414 px; 10 m would be 5.9) and its crown 3.6 wide (4.5 asked).
But the pixels are coarser than the cottage's: the art pixel is about 11.5 file px, so the villager is about 36 art px,
not 58. Imported by the villager rule, each art pixel becomes about 1.6 game px, so the oak will look a little chunkier
than the cottage. Kept for now; a finer redo can follow if it shows in the game.

The owner, seeing it: trees should come small and large "like our real world" too, not one size per kind. So 32 draws
the oak at three younger ages beside the villager (31 is the big old one); the renderer can give each forest tile its own
size. Trees that grow over time would need a simulation task.

### 32. `32-oak-ages-true-size.png` (16:9, Gemini)
Sent in the same chat with the image tool and the 16:9 aspect: the oak at three younger ages beside the villager, at the
cottage's finer pixel size.
```
Create a NEW, separate image on a wide 16:9 canvas. Same pixel art style, the same villager and the same FINE pixel size
as the cottage image (the villager about 58 art pixels tall, every art pixel a small sharp square), not the chunkier
pixels of the big oak image above. Draw a line-up of the same broadleaf oak at three ages, at TRUE SIZE beside the
villager, left to right with clear magenta gaps: 1) a sapling 1.5 m tall, a thin stem with a few small leafy twigs, a
little shorter than the man; 2) a young oak 4 m tall, about 2.4 times his height, a slim trunk and a small round crown;
3) a half-grown oak 7 m tall, about 4 times his height, a sturdy trunk and a broad crown about 5 m across. The villager
stands idle on the far right, facing down-right: the same peasant man as before, 1.7 m tall, short brown hair, brown
belted tunic, light grey trousers, brown shoes. All four stand on one baseline. View: classic 2:1 isometric
three-quarter view from above, the same as the cottage. The trees stand directly on the background: no ground patch, no
grass, no soil, no shadow. Leaves drawn as chunky clumps of pixels lit from the upper left, summer green like the big
oak, 1-pixel dark outlines, limited palette, no smooth shading, no gradients, no anti-aliased edges, no blur.
Background: flat solid magenta #FF00FF with a clear magenta margin so nothing touches the canvas edge. No text, no
frame.
```
Result of 32 (2026-12-09), `32-oak-ages-true-size.png` (from `Gemini_Generated_Image_1olqgt1olqgt1olq.jpeg`, 2752 x 1536).
Three clean oaks of rising size and the villager on about one baseline, lit from above, no ground. Against the
villager (430 px tall = 1.7 m) the sapling is 273 px, about 1.1 m (1.5 asked); the young oak 743 px, about 2.9 m (4
asked); the half-grown oak 1393 px, about 5.5 m (7 asked). So every age came out about three quarters of the size asked,
but the steps between them are right. With 31 (about 9.2 m) the oak now has four sizes: about 1.1, 2.9, 5.5 and 9.2 m.
The art pixel could not be measured cleanly: the repeat distances found were 7, 11, 14, 22, 23, 34 and 35 px, so it is
either about 7 px (the villager about 60 art px, like the cottage) or about 11 px (about 38, as chunky as 31). Kept; the
import tool's grid fit decides it when the sheet is cut.

### 33. `33-pine-ages-true-size.png` (16:9, Gemini)
Sent in the same chat with the image tool and the 16:9 aspect: a conifer at three ages, so forests can mix kinds and sizes.
```
Create a NEW, separate image on a wide 16:9 canvas. Same pixel art style, the same villager and the same FINE pixel size
as the cottage image (the villager about 58 art pixels tall, every art pixel a small sharp square). Draw a line-up of
the same evergreen conifer, a Scots pine, at three ages, at TRUE SIZE beside the villager, left to right with clear
magenta gaps: 1) a pine seedling 1 m tall, a small cone of short needled twigs, about 0.6 times the man's height; 2) a
young pine 3.5 m tall, about 2 times his height, a narrow cone of dense needle tufts down to the ground; 3) a half-grown
pine 7 m tall, about 4 times his height, a straight reddish-brown trunk bare in its lower third and layered tufts of
needles in a tall cone. The villager stands idle on the far right, facing down-right: the same peasant man as before,
1.7 m tall, short brown hair, brown belted tunic, light grey trousers, brown shoes. All four stand on one baseline.
View: classic 2:1 isometric three-quarter view from above, the same as the oaks. The trees stand directly on the
background: no ground patch, no grass, no soil, no shadow. Needles drawn as chunky clumps of pixels lit from the upper
left, deep blue-green with lighter tips, 1-pixel dark outlines, limited palette, no smooth shading, no gradients, no
anti-aliased edges, no blur. Background: flat solid magenta #FF00FF with a clear magenta margin so nothing touches the
canvas edge. No text, no frame.
```
Result of 33 (2026-12-09), `33-pine-ages-true-size.png` (from `Gemini_Generated_Image_wyx9uawyx9uawyx9.jpeg`, 2752 x 1536).
A pine seedling, a young pine with needles to the ground and a half-grown pine with a bare reddish trunk and layered
tufts, with the villager on about one baseline. Against the villager (527 px = 1.7 m) the seedling is 356 px, about 1.15
m (1 asked); the young pine 883 px, about 2.85 m (3.5 asked); the half-grown pine 1468 px, about 4.7 m (7 asked). As
with the oaks, the bigger trees come out smaller than asked. The villager is drawn at 9 file px per art pixel, so he is
about 58 art px tall as asked; the pines are drawn coarser, at about 11.4 file px per art pixel (1.27 times chunkier).
Defect: a small oak sprig floats on its own above the seedling (x 207-343, y 957-1117). It is a separate shape, so the
cut drops it; no redo is needed for it.

### 34. `34-pine-mature-true-size.png` (9:16, Gemini)
Sent in the same chat with the image tool and the 9:16 aspect: the tall mature pine the line-up 33 leaves out. It also
asks for one art pixel size for tree and villager and for nothing else in the picture, after 33's mixed sizes and stray
sprig.
```
Create a NEW, separate image on a tall portrait 9:16 canvas (taller than wide). Same pixel art style and the same
villager at the same size as the pine line-up image above. Draw ONE tall mature Scots pine at TRUE SIZE beside the
villager: 15 m tall, about 9 times his height, a straight reddish-brown trunk bare for its lower half with a few broken
branch stubs, and a flat-topped crown of layered needle tufts in its upper third, about 5 m across. The villager stands
apart to the lower right of the trunk with a clear magenta gap, idle, facing down-right: the same peasant man as before,
1.7 m tall, short brown hair, brown belted tunic, light grey trousers, brown shoes. Both stand on one baseline. View:
classic 2:1 isometric three-quarter view from above, the same as before. The tree stands directly on the background: no
ground patch, no grass, no soil, no shadow. Draw the pine and the villager with the same art pixel size: every art pixel
one small sharp square of the same size. Needles drawn as chunky clumps of pixels lit from the upper left, deep
blue-green with lighter tips, 1-pixel dark outlines, limited palette, no smooth shading, no gradients, no anti-aliased
edges, no blur. Background: flat solid magenta #FF00FF with a clear magenta margin so nothing touches the canvas edge.
Nothing else in the picture: no extra leaves or sprigs. No text, no frame.
```
Result of 34 (2026-12-09), `34-pine-mature-true-size.png` (from `Gemini_Generated_Image_iybpzhiybpzhiybp.jpeg`, 1536 x 2752).
A tall pine with a flat-topped crown of layered tufts and a long bare reddish trunk with broken stubs and roots; the
villager stands apart at the lower right; nothing else in the picture. The tree is 7.2 villager heights (2645 px against
368 px), about 12.2 m (15 asked); the crown is 3.8 villager heights across, about 6.5 m (5 asked). The villager is drawn
at about 6.35 file px per art pixel (about 58 art px tall), the tree at about 7.2 (1.13 times chunkier; 33's were 1.27).
With 33 the pine has four sizes: about 1.15, 2.85, 4.7 and 12.2 m.

### 35. `35-house-slate-true-size.png` (1:1, Antigravity)
The game draws three house designs (`house_thatch`, `house_slate`, `house_tile` from `03-houses.png`); 30b redrew the
thatched cottage at true size. 35 and 36 do the other two, one image per message, 35 first. Antigravity can attach
files, so it gets the true-size cottage as the scale and style reference.

Why a square canvas: in 30b (16:9) the cottage is 1915 x 1504 px against a 345 px villager, so 5.55 villager heights
wide (true size 5.76: 96 %) but only 4.36 tall (true size about 5.4: 81 %), and it touches the top of the image. The
generators draw about 450-480 art pixels along the long side of an image, so a 16:9 image is only about 270 art pixels
tall at the villager's 58. A house's picture height runs from the front corner of its footprint up to the far end of
its ridge: the footprint diamond of a 6 m cell is 334 x 167 px at the 58 px villager (2:1 projection: 39.4 px per
metre, verticals x 0.866). The two-storey house below is therefore about 400 x 340 art px (6.9 x 5.8 villager heights)
and needs a square canvas; so does the L-house in 36 (about 300 x 334 px, 5.1 x 5.8).

Attach: `03-houses.png` (the design: top middle), `30b-cottage-true-size.png` (the villager's size and the pixel art
next to a true-size building), `05-villager.png` (the person).
Target: two storeys on the cottage's 6 m square footprint; eaves at 4.8 m (2.8 villager heights), ridge at 8 m (4.7),
door 2 m. In the picture: about 6.9 villager heights tall and 5.8 wide.
```
Isometric 2:1 pixel art, ONE building on a SQUARE 1:1 canvas, for a medieval village simulation. The timber-framed house
with the grey slate roof from the top middle of the attached houses sheet, keeping its design: a low stone plinth,
cream plaster walls between dark oak beams, a ground floor and an upper floor, small dark windows, a dark wooden door,
a steep grey slate roof with a straight ridge. Draw it at TRUE SIZE next to a person, in the same pixel art style and at
the same scale as the attached true-size cottage image (the cottage with the villager on its right).
Beside it stands the same villager, idle, facing down-right, STANDING APART to the right of the house with a clear
magenta gap. He is about 58 art pixels tall, as in the cottage image.
True size: the villager is 1.7 m tall. The house stands on the same square footprint as the attached cottage, 6 m on a
side, 3.5 times his height across. Its walls reach 2.8 times his height at the eaves (two storeys) and the roof ridge
4.7 times his height above the ground. The door is a little taller than he is. In the picture the house is about 7
times his height tall, from the front corner at the bottom to the top of the roof, and about 6 times his height wide:
much taller than the cottage. The house and the villager together fill most of the canvas height.
View: the same 2:1 isometric three-quarter view as the attached cottage: the front corner toward the viewer, the door
wall facing down-right, the gable end facing down-left.
Pixel art like the attached true-size cottage: limited palette, 1-pixel dark outlines, every art pixel a sharp square
block, no smooth shading, no gradients, no anti-aliased edges, no blur. Light from the upper left.
Nothing else in the picture: no ground patch, no grass, no path, no shadow, no text, no frame. A clear magenta margin
around the house and the villager; nothing touches the canvas edge. Flat solid magenta #FF00FF background.
```

Result of 35 (2026-12-09, Antigravity, 1024 x 1024): the design is right (stone plinth, two timber-framed storeys,
slate roof, the villager apart on the right, clean magenta), but the house is too small for the villager. Against him
(226 px) it is 904 x 987 px: 4.00 villager heights wide (5.8 asked, 69 %) and 4.37 tall (6.9 asked, 63 %), and the door
is about 0.85 of his height. The villager is 22 % of the canvas height, as in 30b: the generators seem to keep him
there and fit the building into the rest, and the house's height matches the ridge's 4.7 heights, as if read as the
picture height. 35b asks again with picture sizes only and a smaller villager.

### 35b. `35b-house-slate-true-size.png` (1:1, Antigravity)
Attach: `35-house-slate-true-size.png` (the design to keep).
```
Redraw the attached image as a NEW image: exactly the same timber-framed house with the grey slate roof and the same
villager, in the same style and the same view, on a SQUARE 1:1 canvas, but at TRUE SIZE. In the attached image the
villager is far too big for the house: the house is only 4.4 times his height and its door is shorter than he is. At
true size the house in the picture is 7 times his height tall, from the bottom of its front corner to the top of the
roof, and 6 times his height wide, and the door is a little taller than he is. So the house fills almost the whole
canvas and the villager is SMALL: only about one seventh of the image height. Keep the detail by drawing finer pixels:
every art pixel a sharp 2x2 block of screen pixels, the villager about 58 art pixels tall. He stands apart to the right
of the house with a clear magenta gap, idle, facing down-right. 1-pixel dark outlines, limited palette, no smooth
shading, no gradients, no anti-aliased edges, no blur, light from the upper left. Nothing else in the picture: no ground
patch, no shadow, no text, no frame. Flat solid magenta #FF00FF background with a clear magenta margin so nothing touches
the canvas edge.
```

Result of 35b (2026-12-09, Antigravity, 1024 x 1024): not usable. The house is the same image as 35 (0.4 % of its
pixels differ); only the villager was redrawn, smaller (129 px) and blurred rather than in clean pixels. Against him the
house is now 7.0 x 7.65 villager heights (121 % and 111 % of true size), but its art pixel is still about 3.9 image px
and his about 2.2, so the two do not share a grid.

**What 35 and 35b show, with 28-34.** The generators draw pixel art about 240-270 art pixels along the short side of an
image whatever its aspect (16:9: 28 271, 30b 267; 9:16: 34 242; 1:1: 35 262) and about 430-480 along the long side;
asked for finer pixels, 30b moved from 213 to 267 on the short side and 35b not at all. With the villager at 58 art px:
- a two-storey house on a true 2:1 cell (6 m = 334 px wide) is about 334 x 400 art px: over the limit on both sides,
  so it cannot be drawn at one texel per art pixel in one image. Even the one-storey cottage (about 334 x 314) was
  squeezed to 81 % of its height in 30b;
- on a 204 px cell (the handoff's 35 px per metre plan: the ground at about 0.6 of true size, heights true) the same
  house is about 204 x 350 and fits a 9:16 image, with the villager in the empty corner below the house's right side;
- the dragon's walk poses fit 16:9 like 28 and 29b. An attack pose with raised wings would not (about 350 x 400), so
  the attack prompts keep the wings spread low and the fire forward.

The owner chose the 204 px cell (2026-12-09 evening; ISO handoff, "World scale decided: 204 px cells"). Batch 9 below
redraws the houses that way, one image per message.

### 37. `37-dragon-true-size-walk.png` (16:9, Antigravity)
Attach: `28-dragon-true-size-idle.png` (the design, size and pixel scale to keep exactly), `12c-dragon.png` (its top row
is the walking pose wanted), `05-villager.png` (the person, for size).
```
Isometric pixel art, ONE large creature on a 16:9 canvas, for a medieval village simulation. The same red dragon as in
the attached true-size dragon image, at exactly the same size and pixel scale, with the same villager at the same size
as there. Keep its design exactly: deep red armoured scales, gold horns and spine tips, cream belly plates, a
crocodile-raptor head, two hind legs, the wings are its forelimbs (no separate front legs), a long tail tapering to a
plain point.
Pose: WALKING, mid-stride, facing DOWN-RIGHT toward the viewer, like the walking dragons in the top row of the attached
12c sheet: one hind leg stepping forward and the other pushing back, the folded wings used as front legs with the wing
claws on the ground, the head held forward and a little low, the tail trailing back toward the upper left.
The villager stands idle, facing down-right, STANDING APART from the dragon: a clear magenta gap at least as wide as he
is between him and every part of the dragon. He must not touch or overlap the dragon.
Same pixel art as the attached true-size image: limited palette, 1-pixel dark outlines, every art pixel a sharp 3x3
square, no smooth shading, no gradients, no anti-aliased edges.
Nothing else in the picture. A clear magenta margin around the dragon and the villager; nothing touches the canvas edge.
Light from the upper left. Flat solid magenta #FF00FF background, no ground, no shadow, no text.
```

Result of 37 (2026-12-09, Antigravity, 1344 x 756): not usable, a copy of 28 (the same boxes; 1.2 % of the pixels
differ by more than noise). With 28 attached as "the design and size to keep exactly" the tool returned it instead of a
new pose, as it returned 35 for 35b. 29b worked because a back view cannot be copied from a front view. 37b goes back to
28's own recipe: the 12c sheet for the design and the pose, the villager sheet for size, the size in villager heights.

### 37b. `37b-dragon-true-size-walk.png` (16:9, Antigravity)
Attach: `12c-dragon.png` (its top row is the walking pose wanted), `05-villager.png` (the person, for size). Not 28.
```
Isometric pixel art, ONE large creature on a 16:9 canvas, for a medieval village simulation. The red dragon from the
attached dragon sheet, keeping its design exactly: deep red armoured scales, gold horns and spine tips, cream belly
plates, a crocodile-raptor head, two hind legs, the wings are its forelimbs (no separate front legs), a long tail
tapering to a plain point.
Pose: WALKING, like the walking dragons in the top row of the attached sheet: mid-stride, facing DOWN-RIGHT toward the
viewer, the near hind leg stepping forward and the far hind leg pushing back, the folded wings used as front legs with
one wing claw lifted off the ground, the head held forward and a little low, the tail trailing back toward the upper
left. A walking pose, not a standing one: the legs are clearly apart.
TRUE SIZE: apart from the dragon stands the villager from the attached villager sheet, idle, facing down-right, as a size
reference, with a clear magenta gap at least as wide as he is between him and every part of the dragon. The dragon
stands 3.8 times as tall as the villager (6.5 m against 1.7 m) and is 9.4 times his height from nose to tail tip (16 m).
The dragon is huge next to him: do not shrink it to make room; it fills most of the canvas width.
Pixel art: limited palette of about 16 colours, 1-pixel dark outlines, drawn so the villager is about 40 art pixels
tall, then the whole image enlarged exactly 3x with nearest-neighbour so every art pixel is a sharp 3x3 square. No
smooth shading, no gradients, no anti-aliased edges.
Nothing else in the picture. A clear magenta margin around the dragon and the villager; nothing touches the canvas edge.
Light from the upper left. Flat solid magenta #FF00FF background, no ground, no shadow, no text.
```

Result of 37b (2026-12-09, Antigravity, 1344 x 756): a real walking pose (legs apart, a wing claw lifted), but not at
28's scale: the villager came out 261 px tall (163 in 28), so the dragon is 2.70 villager heights tall and 3.40 wide
(28: 4.07 and 5.71) and its art pixel about 4.5 image px. Imported by the villager rule it would be two thirds the size
of the idle frame: not usable. The same size words gave 4.07 in 28: without a size reference image the tool's villager
size varies widely.

### 37c. `37c-dragon-true-size-walk-left.png` (16:9, Antigravity)
The trick that kept 28's scale in 29b: attach 28 and ask for a view the tool cannot copy. 37c asks for the walk facing
down-left, lit from the upper right; the importer mirrors it into a down-right walk lit from the upper left.
Attach: `28-dragon-true-size-idle.png` (the design, size and pixel scale to keep exactly), `12c-dragon.png` (its top row
is the walking pose wanted), `05-villager.png`.
```
Isometric pixel art, ONE large creature on a 16:9 canvas, for a medieval village simulation. The same red dragon as in
the attached true-size dragon image, at exactly the same size and pixel scale, with the same villager at the same size
as there. Keep its design exactly: deep red armoured scales, gold horns and spine tips, cream belly plates, a
crocodile-raptor head, two hind legs, the wings are its forelimbs (no separate front legs), a long tail tapering to a
plain point.
Pose: WALKING, mid-stride, and now facing DOWN-LEFT toward the viewer: the mirror image of the attached true-size
dragon's direction, with its head at the lower left and its tail trailing back toward the upper right. The legs as in
the walking dragons in the top row of the attached 12c sheet: the near hind leg stepping forward and the far hind leg
pushing back, one wing claw lifted off the ground, the head held forward and a little low.
The villager stands idle, facing down-left, STANDING APART from the dragon: a clear magenta gap at least as wide as he
is between him and every part of the dragon. He must not touch or overlap the dragon.
This image will be mirrored, so the light comes from the UPPER RIGHT.
Same pixel art as the attached true-size image: limited palette, 1-pixel dark outlines, every art pixel a sharp 3x3
square, no smooth shading, no gradients, no anti-aliased edges.
Nothing else in the picture. A clear magenta margin around the dragon and the villager; nothing touches the canvas edge.
Flat solid magenta #FF00FF background, no ground, no shadow, no text.
```

Result of 37c (2026-12-09, Antigravity, 1344 x 756): not usable. At 28's scale (4.08 villager heights, villager 163 px)
but it is 28 mirrored, not a new pose: mirrored back and shifted 31 px it differs from 28 on 6.6 % of the pixels (37b,
a new drawing, on 20.5 %).

**What 37-37c show.** With an earlier true-size image attached, the tool copies it (37, 35b) or mirrors it (37c) when
the asked change is small enough to skip; it redrew only for a view it could not copy (29b, the back). Without one, it
draws the new pose but the villager's size drifts (37b: 261 px against 163 in 28), so the subject comes out at another
scale. No prompt tried gives a second pose of one creature at one scale. The dragon's walk and attack stay on hold;
the renderer can bob the idle frames for walking, as `back_walk` already reuses the idle frame. 38 is on hold too.

### 38. `38-dragon-true-size-walk-back.png` (16:9, Antigravity)
On hold (see "What 37-37c show").
Attach: `12c-dragon.png` (its bottom row is the walking pose wanted), `05-villager.png`.
```
Isometric pixel art, ONE large creature on a 16:9 canvas, for a medieval village simulation. The same red dragon as in
the attached true-size dragon image, at exactly the same size and pixel scale, with the same villager at the same size
as there. Keep its design exactly: deep red armoured scales, gold horns and spine tips, cream belly plates, a
crocodile-raptor head, two hind legs, the wings are its forelimbs (no separate front legs), a long tail tapering to a
plain point.
Pose: WALKING, mid-stride, facing UP-RIGHT, away from the viewer, like the walking dragons in the bottom row of the
attached 12c sheet: its body runs diagonally from the tail at the lower left to the head at the upper right; we see its
back, the spine ridge and the folded wings from behind, one hind leg stepping forward and the other pushing back, the
wing claws on the ground; no belly plates show.
The villager stands idle, seen from behind (facing up-right), STANDING APART from the dragon: a clear magenta gap at
least as wide as he is between him and every part of the dragon. He must not touch or overlap the dragon.
Same pixel art as the attached true-size image: limited palette, 1-pixel dark outlines, every art pixel a sharp 3x3
square, no smooth shading, no gradients, no anti-aliased edges.
Nothing else in the picture. A clear magenta margin around the dragon and the villager; nothing touches the canvas edge.
Light from the upper left. Flat solid magenta #FF00FF background, no ground, no shadow, no text.
```

### 36. `36-house-tile-true-size.png` (1:1, Antigravity)
Superseded by batch 9 (the 204 px cell): its footprint and picture sizes below are for the 333 px cell. Rewrite it
there, placing the villager with 40's sentence (well in front of the house's right corner, no part of him overlapping it;
his feet lower than the house's front corner).
Attach: `03-houses.png` (the design: top right), `30b-cottage-true-size.png`, `05-villager.png`.
Target: an L-shaped stone house on the same 6 m cell as the other two (the game picks one of the three designs for each
house cell, so they share one footprint). Two wings 3.5 m wide at a right angle along the two back sides, leaving a
2.5 m square notch at the front corner with the door in it; eaves at 3 m (1.8 villager heights), ridges at 5.5 m (3.2),
door 2 m. In the picture: about 5.1 villager heights tall and 5.8 wide.
```
Isometric 2:1 pixel art, ONE building on a SQUARE 1:1 canvas, for a medieval village simulation. The L-shaped stone
house with the red clay-tile roof from the top right of the attached houses sheet, keeping its design: two wings at a
right angle, walls of grey dressed stone, small arched windows, a red clay-tile roof with a ridge along each wing, a
gable end at the front of each wing. Draw it at TRUE SIZE next to a person, in the same pixel art style and at the same
scale as the attached true-size cottage image (the cottage with the villager on its right).
Beside it stands the same villager, idle, facing down-right, STANDING APART to the right of the house with a clear
magenta gap. He is about 58 art pixels tall, as in the cottage image.
True size: the villager is 1.7 m tall. The house stands on the same square footprint as the attached cottage, 6 m on a
side, 3.5 times his height across. The two wings run along the two back sides of that square, each 3.5 m wide (2 times
his height), so the inside corner of the L faces the viewer. Its walls reach 1.8 times his height at the eaves and the
roof ridges 3.2 times his height above the ground. One wooden door, a little taller than he is, in the inside corner of
the L. In the picture the house is about 5 times his height tall, from its lowest wall corner to the top of the roof,
and about 6 times his height wide.
View: the same 2:1 isometric three-quarter view as the attached cottage: the front corner of the footprint toward the
viewer.
Pixel art like the attached true-size cottage: limited palette, 1-pixel dark outlines, every art pixel a sharp square
block, no smooth shading, no gradients, no anti-aliased edges, no blur. Light from the upper left.
Nothing else in the picture: no ground patch, no grass, no path, no shadow, no text, no frame. A clear magenta margin
around the house and the villager; nothing touches the canvas edge. Flat solid magenta #FF00FF background.
```

## Batch 9 (2026-12-09): houses on the 204 px cell
The owner chose the 204 px cell ("เอาที่นายแนะนำอะ"). A 6 m cell is a 204 x 102 px diamond and heights stay true at
34 px per metre (the villager 58 px, 1.7 m), so a building is drawn narrower than its true footprint, as if it stood on
a square about 0.6 as wide, and fits its one cell. Targets at the 58 px villager (V = his height):

| House | Eaves | Ridge | In the picture, wide x tall |
|---|---|---|---|
| thatched cottage (`house_thatch`, the design of 30b) | 2.55 m, 1.5 V | 5.5 m, 3.2 V | 204 x 263 px, 3.5 x 4.5 V |
| two-storey slate house (`house_slate`, the design of 35) | 4.8 m, 2.8 V | 8 m, 4.7 V | 204 x 350 px, 3.5 x 6.0 V |

The picture height runs from the front corner of the footprint to the far end of the ridge. The ridge runs from above
the middle of the gable wall (facing down-left) to above the middle of the back wall opposite it, 76 px above the front
corner, so the height is 76 px plus the ridge's height. Both fit a 9:16 image (about 250 x 450 art px) with the villager
in front of the house's right corner. No earlier true-size house is attached: the tool copies an attached image it is
asked to keep (35b), and 30b's wide footprint is the thing being changed. Measure each result against the villager
(blob boxes) and record it here.

### 39. `39-cottage-204-cell.png` (9:16, Antigravity)
Attach: `03-houses.png` (the design: top left), `05-villager.png` (the person). Not 30b.
Target: 3.5 villager heights wide and 4.5 tall in the picture (204 x 263 px); eaves 1.5, ridge 3.2, the door a little
taller than he is.
```
Isometric 2:1 pixel art, ONE building on a TALL 9:16 canvas, for a medieval village simulation. The stone cottage with
the brown thatched roof from the top left of the attached houses sheet, keeping its design: stone walls, a timber
gable, a wooden door, a small window, a thick thatched roof with a straight ridge.
The villager from the attached villager sheet stands in front of the cottage's right corner, idle, facing down-right,
with a clear magenta gap between him and the cottage. He sets the scale. Measured in his height:
- the cottage is NARROW and TALL: from its left corner to its right corner it is 3.5 times his height wide, and from
  the bottom of its front corner to the top of the roof it is 4.5 times his height tall;
- its walls reach 1.5 times his height at the eaves, and the roof ridge is 3.2 times his height above the ground: a
  steep roof;
- the door is a little taller than he is;
- its footprint is a small square: the two walls we see are the same length.
View: the same 2:1 isometric three-quarter view as the attached houses sheet: the front corner of the cottage toward the
viewer, the door wall facing down-right, the gable end facing down-left. The walls stand directly on the background,
with no ground patch.
Pixel art: limited palette of about 16 colours, 1-pixel dark outlines, drawn so the villager is about 58 art pixels
tall, then the whole image enlarged exactly 3x with nearest-neighbour so every art pixel is a sharp 3x3 square. No
smooth shading, no gradients, no anti-aliased edges, no blur. Light from the upper left.
Nothing else in the picture: no grass, no path, no shadow, no text, no frame. A clear magenta margin around the
cottage and the villager; nothing touches the canvas edge. Flat solid magenta #FF00FF background.
```

Result of 39 (2026-12-09, Antigravity, 756 x 1344): the shape is right for the 204 px cell, a narrow, tall cottage
with a steep thatch (footprint 555 px wide, picture 696 px tall: 0.80 wide per tall, 0.78 asked), and the house and the
villager share one art grid of 3 image px, as asked. But the house is still too small for the villager (188 px, 63 art
px): footprint 2.95 villager heights (3.5 asked, 84 %), picture 3.70 tall (4.5, 82 %), stone walls about 1.0 at the
left corner (1.5, 66 %), gable peak about 2.5 above the middle of its wall (3.2, 77 %), and the door 0.77 of his height
(asked a little taller than him). On its own grid, as the game would import it, the footprint is 185 art px (204, 91 %)
and the door 48 art px against the people's 58. He also stands with no gap: his head is drawn over the bottom edge of the door wall, so the house and he key out as one blob. Kept as a
fallback; 39b asks for the same cottage larger against him.

### 39b. `39b-cottage-204-cell.png` (9:16, Antigravity)
Attach: `03-houses.png` (the design: top left), `05-villager.png`. Not 39 (the tool copies an attached image of the same
subject) and not 30b.
```
Isometric 2:1 pixel art, ONE building on a TALL 9:16 canvas, for a medieval village simulation. The stone cottage with
the brown thatched roof from the top left of the attached houses sheet, keeping its design: stone walls, a timber
gable, a wooden door, a small window, a thick thatched roof with a straight ridge.
The villager from the attached villager sheet stands well in front of the cottage's right corner, idle, facing
down-right, with a clear magenta gap between him and the cottage: no part of him overlaps it.
The cottage is BIG next to him and he is small beside it. Measured in his height:
- the door is TALLER than he is: its top is clearly above his head;
- the stone walls are 1.5 times his height at the eaves: he reaches only two thirds of the way up the wall;
- the roof ridge is 3.2 times his height above the ground: a steep roof;
- from its left corner to its right corner the cottage is 3.5 times his height wide, and from the bottom of its front
  corner to the top of the roof 4.5 times his height tall: narrow and tall, on a small square footprint whose two
  visible walls are the same length.
The cottage spans about nine tenths of the canvas width; the villager is about one eighth of the canvas height.
View: the same 2:1 isometric three-quarter view as the attached houses sheet: the front corner of the cottage toward the
viewer, the door wall facing down-right, the gable end facing down-left. The walls stand directly on the background,
with no ground patch.
Pixel art: limited palette of about 16 colours, 1-pixel dark outlines, drawn so the villager is about 56 art pixels
tall, then the whole image enlarged exactly 3x with nearest-neighbour so every art pixel is a sharp 3x3 square. No
smooth shading, no gradients, no anti-aliased edges, no blur. Light from the upper left.
Nothing else in the picture: no grass, no path, no shadow, no text, no frame. A clear magenta margin around the
cottage and the villager; nothing touches the canvas edge. Flat solid magenta #FF00FF background.
```

Result of 39b (2026-12-09, Antigravity, 756 x 1344): worse than 39, not usable. The thatch became wooden shingles,
the villager came out bigger (219 px) on a coarser grid than the house (4 image px against 3), and against him the
cottage is 3.22 villager heights wide and 3.00 tall (39: 3.32 and 3.70). Saying the house is "BIG next to him" did not
help. **39 is kept as the cottage:** on its own grid, against the game's 58 px people, its footprint is 3.19 villager
heights (185 art px, 91 % of the cell), its walls about 1.07 and its door 0.83 of a person, a low cottage door. To import it,
cut the villager off along the wall's bottom edge and repaint the few wall pixels his head hides (about 11 art px along
the edge). This edits the drawn art, so it needs the owner's agreement (29 was redrawn as 29b for the same kind of
overlap). A later redo can try Gemini, whose 30b got the door right, placing the villager as in 40.

### 40. `40-house-slate-204-cell.png` (9:16, Antigravity)
Sent after 39b, in 39's wording (39b's did worse), with 39b's sentence placing the villager clear of the house.
Attach: `03-houses.png` (the design: top middle), `05-villager.png`. Not 35.
Target: 3.5 villager heights wide and 6.0 tall in the picture (204 x 350 px); eaves 2.8, ridge 4.7.
```
Isometric 2:1 pixel art, ONE building on a TALL 9:16 canvas, for a medieval village simulation. The timber-framed house
with the grey slate roof from the top middle of the attached houses sheet, keeping its design: a low stone plinth,
cream plaster walls between dark oak beams, a ground floor and an upper floor, small dark windows, a dark wooden door,
a steep grey slate roof with a straight ridge.
The villager from the attached villager sheet stands well in front of the house's right corner, idle, facing
down-right, with a clear magenta gap between him and the house: no part of him overlaps it. He sets the scale. Measured
in his height:
- the house is NARROW and TALL: from its left corner to its right corner it is 3.5 times his height wide, and from the
  bottom of its front corner to the top of the roof it is 6 times his height tall;
- its walls reach 2.8 times his height at the eaves (two storeys), and the roof ridge is 4.7 times his height above
  the ground: a steep roof;
- the door is a little taller than he is;
- its footprint is a small square: the two walls we see are the same length.
View: the same 2:1 isometric three-quarter view as the attached houses sheet: the front corner of the house toward the
viewer, the door wall facing down-right, the gable end facing down-left. The walls stand directly on the background,
with no ground patch.
Pixel art: limited palette of about 16 colours, 1-pixel dark outlines, drawn so the villager is about 58 art pixels
tall, then the whole image enlarged exactly 3x with nearest-neighbour so every art pixel is a sharp 3x3 square. No
smooth shading, no gradients, no anti-aliased edges, no blur. Light from the upper left.
Nothing else in the picture: no grass, no path, no shadow, no text, no frame. A clear magenta margin around the house
and the villager; nothing touches the canvas edge. Flat solid magenta #FF00FF background.
```

Result of 40 (2026-12-09, Antigravity, 756 x 1344): not usable. A good timber-framed house with a slate roof, the
villager clear of it, house and villager on one 3 px grid; but against him (188 px) it is 3.81 villager heights tall
(6.0 asked, 63 %) and 3.77 wide with the eaves, its walls about 1.7 at the left corner (2.8 asked) with two storeys
lower than he is, and its door about 0.7 of his height. The footprint is not square: the gable wall spans 255 px across
and the door wall 365 px. On its own grid the footprint is about 207 art px wide, as wanted, but the walls are about 105
art px (162 wanted) and the door about 43 (68 wanted).

**What 39-40 show.** Asked for a narrow, tall house on the 204 px cell, Antigravity draws the narrow footprint (39) but
not the heights: against the villager its houses come out at 63-85 % of the asked height (35: 63 %, 39: 82 %, 39b: 67 %,
40: 63 %), with walls and doors at 0.7-0.8 of his height, as if people were drawn half again too large next to
buildings. Saying so more strongly (39b) made it worse. Gemini's 30b, a redraw asked in the same chat after its first
try, got the door right. Next, with the owner: accept 39 as the cottage; try the slate and tile houses in Gemini (text
only, in the chat that holds 30b); or have the importer raise a house's walls by repeating rows of its wall band (an
edit of the drawn art, so only with the owner's agreement).

## Batch 10 (2026-12-10): houses in Gemini
Gemini web in the app's built-in browser, text only, after Antigravity's houses came out at 63-85 % of the asked height
(batch 9). Targets as in batch 9 (V = the villager's height): the cottage 3.5 x 4.5 V (eaves 1.5, ridge 3.2) and the
two-storey slate house 3.5 x 6.0 V (eaves 2.8, ridge 4.7); new, the L-shaped one-storey stone house with a red clay-tile
roof (`house_tile`, the tile house of `03-houses.png`; 36 was never made) at 3.5 x 4.5 V (eaves 1.8, ridge 3.2). In each,
the door a little taller than the villager. Gemini's 9:16 picture is 768 x 1376 on the page (1536 x 2752 when downloaded).
Measured on the page: blob boxes keyed off the magenta, against the villager, and the art-pixel period by the phase
alignment of colour edges.

**40b is in the repo; 39d is not yet.** This time the built-in browser saved none of Gemini's downloads (the menu said
the full size was downloading, but no file arrived). The owner downloaded 40b (2026-12-10): Gemini's full-size picture,
a 1536 x 2752 JPEG, saved as `40b-house-slate-204-cell.png` with no other change; on it the villager is 436 px and the
house 3.27 x 5.50 V, as measured on the page. 39d waits in the Gemini chat "Pixel Art Dragon Sheet" (the one that holds
30b) for the owner to download: the fourth picture from the end of that chat (41i, the last, is a candidate for the tile
house). Since batch 11 (2026-12-11) added six pictures to that chat, 39d is the tenth from its end, and the tile house
is 41k.

### 40b. `40b-house-slate-204-cell.png` (9:16, Gemini)
Sent in the chat that holds 30b, after its cottage pictures, as a new picture that uses them only for the style, the
pixel size, the view and the villager.
```
Create a NEW, separate image on a TALL portrait 9:16 canvas (taller than wide). Do not edit or reuse any earlier image:
use the cottage images above only as the reference for the pixel art style, the pixel size, the 2:1 isometric view and
the villager. Isometric 2:1 pixel art, ONE building for the same medieval village simulation: a NARROW, TALL two-storey
timber-framed house drawn at TRUE SIZE next to the same villager. The house: a low pale stone plinth, cream plaster
walls between dark oak beams, a ground floor and an upper floor, small dark windows, a dark wooden plank door in the
wall that faces down-right, and a steep grey slate roof with a straight ridge; the plastered gable end faces down-left.
Its footprint is a SMALL SQUARE, only 3.7 m on a side: the two walls we see are exactly the same length. True sizes: the
villager is 1.7 m tall. The door is 2 m tall, a little TALLER than the man: its top is clearly above his head. Each
storey is 2.4 m high, so the walls are 4.8 m high at the eaves, almost 3 times the man's height, and the roof ridge is 8
m above the ground, 4.7 times his height. In the picture the house is 3.5 times his height wide, from its left corner to
its right corner, and 6 times his height tall, from the bottom of its front corner to the top of the roof. The villager
stands well in front of the house's right corner, idle, facing down-right, with a clear magenta gap between him and the
house: no part of him overlaps it. Draw the man about 58 art pixels tall, about one eighth of the canvas height, with
every art pixel the same size for the man and the house; the house fills about three quarters of the canvas height.
View: classic 2:1 isometric three-quarter view from above, the front corner of the house toward the viewer. The walls
stand directly on the background: no ground patch, no grass, no path. Pixel art: limited palette of about 16 colours,
1-pixel dark outlines, every art pixel a sharp square block, no smooth shading, no gradients, no anti-aliased edges, no
blur. Light from the upper left. Nothing else in the picture: no shadow, no text, no frame. Flat solid magenta #FF00FF
background with a clear magenta margin so nothing touches the canvas edge.
```

Result of 40b (2026-12-10): **the best house so far; kept (downloaded by the owner).** Against the villager (218 px):
3.27 V wide and 5.50 tall (6.0 asked, 92 %); the walls about 2.8 V at the front corner, as asked; the ridge about 4.3 V
(4.7, 92 %); the footprint nearly square (the two visible walls 322 and 358 px across; 40 had 255 and 365) and 3.12 V
along its base; the door 0.98 V, outline to outline. The house is drawn on a coarser grid than the villager (4.22
against 3.64 page px, 1.16x). On its own grid the footprint is 161 art px and the picture 284 tall; at the people's
scale (V = 58 art px) 181 by 319, the footprint 89 % of the 204 px cell.

### 39c. `39c-cottage-204-cell.png` (9:16, Gemini)
```
Create a NEW, separate image on a TALL portrait 9:16 canvas (taller than wide). Do not edit or reuse any earlier image:
use the images above only as the reference for the pixel art style, the pixel size, the 2:1 isometric view and the
villager. Isometric 2:1 pixel art, ONE building for the same medieval village simulation: the same small stone cottage
with the thick brown thatched roof as in the cottage images above, but NARROW and TALL, drawn at TRUE SIZE next to the
same villager. The cottage: walls of rough grey fieldstone, a timber-framed gable end with cream plaster between dark
oak beams, a plain wooden plank door in the wall that faces down-right, one small square window with a wooden frame, and
a thick brown thatched roof with a straight ridge; the gable end faces down-left. Its footprint is a SMALL SQUARE, only
3.7 m on a side: the two walls we see are exactly the same length. True sizes: the villager is 1.7 m tall. The door is 2
m tall, a little TALLER than the man: its top is clearly above his head. The stone walls are 2.5 m high at the eaves,
1.5 times the man's height, and the roof ridge is 5.5 m above the ground, 3.2 times his height: a steep roof. In the
picture the cottage is 3.5 times his height wide, from its left corner to its right corner, and 4.5 times his height
tall, from the bottom of its front corner to the top of the roof. The villager stands well in front of the cottage's
right corner, idle, facing down-right, with a clear magenta gap between him and the cottage: no part of him overlaps it.
Draw the man about 58 art pixels tall, about one eighth of the canvas height, with every art pixel the same size for the
man and the cottage. View: classic 2:1 isometric three-quarter view from above, the front corner of the cottage toward
the viewer. The walls stand directly on the background: no ground patch, no grass, no path. Pixel art: limited palette
of about 16 colours, 1-pixel dark outlines, every art pixel a sharp square block, no smooth shading, no gradients, no
anti-aliased edges, no blur. Light from the upper left. Nothing else in the picture: no shadow, no text, no frame. Flat
solid magenta #FF00FF background with a clear magenta margin so nothing touches the canvas edge.
```

Result of 39c: not usable. It copied 40b's two-storey shape, thatched (the same blob boxes).

### 39d. `39d-cottage-204-cell.png` (9:16, Gemini, a redraw asked in the same chat)
```
Redraw the cottage image above as a NEW image. It copied the two-storey house before it, so the cottage came out two
storeys tall, which is wrong. The cottage has ONE storey only: its stone walls are only 1.5 times the man's height at
the eaves (he reaches two thirds of the way up the wall), the plank door is a little taller than he is and reaches
almost up to the eaves, and there is no upper floor and no upper windows. Above the low walls there is only the steep
thick thatched roof, its ridge 3.2 times his height above the ground. The whole cottage is 4.5 times his height tall in
the picture, from the bottom of its front corner to the top of the roof: clearly lower than the two-storey house, with
much more empty magenta above it. Keep everything else: the same small square footprint 3.5 times his height across, the
same villager at the same size and place in front of the right corner with a clear gap, the timber-framed gable end with
cream plaster facing down-left, the plank door in the stone wall facing down-right, one small square window, the thick
brown thatched roof with a straight ridge, the same pixel size for the man and the cottage, 1-pixel dark outlines, no
smooth shading, flat solid magenta #FF00FF background, nothing else in the picture.
```

Result of 39d (2026-12-10): one storey now; **kept as the cottage, to be downloaded** (better than Antigravity's 39).
Against the villager (240 px): 3.17 V wide with the eaves (the thatch nearly touches the canvas sides) and 3.94 tall
(4.5 asked, 88 %); the footprint square, about 2.93 V along its base; the stone wall about 1.25 V at the front corner
below the thatch (1.5 asked); the door about 1.0 V (39: 0.77). House and villager nearly share one grid (4.30 against
4.06 page px, 1.06x). At the people's scale the footprint is about 170 art px (83 % of the cell) and the picture 229 tall
(263 wanted).

### 41. `41-house-tile-204-cell.png` (9:16, Gemini)
```
Create a NEW image in the same style, scale and layout as the one-storey cottage above: the same small square footprint
3.5 times the man's height across, the same villager at the same size and place in front of the right corner with a
clear magenta gap, the same pixel size for the man and the building. This time the building is an L-SHAPED one-storey
stone house with a red clay-tile roof: walls of grey dressed stone in smooth cut blocks, small arched windows, a red
clay-tile roof. Its two wings run along the two BACK sides of the square footprint, each wing a little more than half
the footprint wide, so the inside corner of the L faces the viewer and a small open square notch is left at the front
corner of the footprint. Each wing has its own straight roof ridge, the two ridges meet at a right angle above the back
corner, and each wing ends in a stone gable at its front end. One wooden plank door, a little taller than the man, in
the inside corner of the L. The walls are 1.8 times his height at the eaves, and the roof ridges are 3.2 times his
height above the ground. Classic 2:1 isometric three-quarter view from above. 1-pixel dark outlines, limited palette, no
smooth shading, no gradients, no anti-aliased edges, light from the upper left. The walls stand directly on the
background: no ground patch, no grass, no shadow, no text, nothing else in the picture. Flat solid magenta #FF00FF
background with a clear magenta margin so nothing touches the canvas edge.
```

Result of 41: not usable. A good L-shaped house, but small: 3.08 V wide and 2.87 tall (4.5 asked, 64 %), the door about
0.7 V.

### 41b. (a redraw asked in the same chat)
```
Redraw the L-shaped house above as a NEW image: the same design (grey dressed stone, small arched windows, red clay-tile
roof, two wings along the back sides with the notch and the door at the front) and the same villager at the same size
and place, but the house is TOO SMALL for the man. Its door is shorter than he is and its walls barely reach above his
head. Real sizes: the man is 1.7 m tall. The door is 2 m tall, a little TALLER than the man: its top is clearly above
his head. The stone walls are 3 m high at the eaves, 1.8 times his height: he reaches only just over half way up the
wall. The roof ridges are 5.5 m above the ground, 3.2 times his height. In the picture the house is about 4.5 times his
height tall, from the lowest wall corner to the top of the roof, and its footprint stays 3.5 times his height across, so
the house is TALL and NARROW: grow it upward, not wider. Keep the same pixel size for the man and the house, 1-pixel
dark outlines, no smooth shading, flat solid magenta #FF00FF background with a clear margin, nothing else in the
picture.
```

Result of 41b: the same picture as 41 (the same blob boxes).

### 41c and 41d (9:16, Gemini, each in a new chat)
Without earlier pictures in the chat, the prompt describes the villager. 41d is 41c with the size sentences changed
(below the block).
```
Create an image: isometric 2:1 pixel art on a TALL portrait 9:16 canvas, ONE building for a medieval village simulation
game, drawn at TRUE SIZE next to one villager for scale. The building: an L-SHAPED one-storey stone house with a red
clay-tile roof: walls of grey dressed stone in smooth cut blocks, small arched windows, a red clay-tile roof. It stands
on a SMALL SQUARE footprint 3.7 m on a side; its two wings run along the two BACK sides of that square, each wing 2.2 m
wide, so the inside corner of the L faces the viewer and a small open square notch, 1.5 m on a side, is left at the
front corner. Each wing has its own straight roof ridge, the two ridges meet at a right angle above the back corner, and
each wing ends in a stone gable at its front end. One wooden plank door in the inside corner of the L. The villager: a
medieval peasant man with short brown hair, a brown tunic with a belt, light grey trousers and brown shoes, standing
idle and facing down-right, well in front of the house's right side with a clear magenta gap: no part of him overlaps
the house. True sizes: the man is 1.7 m tall. The door is 2 m tall, a little TALLER than the man: its top is clearly
above his head. The stone walls are 3 m high at the eaves, 1.8 times his height. The roof ridges are 5.5 m above the
ground, 3.2 times his height. The house is TALL and NARROW: in the picture it is 3.5 times his height wide and about 4.5
times his height tall, from its lowest wall corner to the top of the roof. Draw the man about 58 art pixels tall, about
one eighth of the canvas height, with every art pixel the same size for the man and the house; the house fills more than
half of the canvas height. View: classic 2:1 isometric three-quarter view from above. The walls stand directly on the
background: no ground patch, no grass, no path. Pixel art: limited palette of about 16 colours, 1-pixel dark outlines,
every art pixel a sharp square block, no smooth shading, no gradients, no anti-aliased edges, no blur. Light from the
upper left. Nothing else in the picture: no shadow, no text, no frame. Flat solid magenta #FF00FF background with a
clear magenta margin so nothing touches the canvas edge.
```

41d instead: "The house is TALL and NARROW: in the picture it is 3.5 times his height wide and 4.5 times his height tall, from its lowest wall corner to the top of the roof. Draw the man about 58 art pixels tall, one seventh of the canvas height, with every art pixel the same size for the man and the house. The house fills TWO THIRDS of the canvas height and almost the whole canvas width: the man is small beside it, and standing next to its wall he would reach only just over half way up to the eaves."

Result of 41c: 3.58 V wide and 3.34 tall (74 %), the door about 0.65 V. Result of 41d: 4.21 V wide and 3.53 tall (78 %),
the door 0.63-0.71 V; asked to fill two thirds of the canvas height, the house filled the width instead.

### 41e-41g. Edits in Gemini's image editor
The Edit button on a picture opens an editor that changes the picture from a description. The chat then shows the edited
picture in place of the original; Undo in the editor brings the original back. 41e and 41f were made on 40b and undone,
41g on 39c and undone; after a reload of the chat, 40b and 39c are as they were.

41e, on 40b:
```
Replace the house with a different building and keep everything else exactly as it is: the villager (same size, same
place, same pose), the pixel size, the 2:1 isometric view, the flat magenta background, and the house's footprint (the
same small square on the ground, with the same left, right and front corners). The new building: an L-SHAPED ONE-storey
house of grey dressed stone in smooth cut blocks with a red clay-tile roof. Its two wings run along the two BACK sides
of the square footprint, each wing a little more than half of the square's side wide, so the inside corner of the L
faces the viewer and a small open square notch is left at the front corner. Each wing has its own straight roof ridge,
the two ridges meet at a right angle above the back corner, and each wing ends in a stone gable at its front end. One
wooden plank door in the inside corner of the L, a little taller than the villager: its top is above his head. Small
arched windows. True sizes against the villager: the stone walls are 1.8 times his height at the eaves, lower than the
present house's walls, and the roof ridges are 3.2 times his height above the ground. The whole building is 4.5 times
his height tall, from its lowest wall corner to the top of the roof: lower than the present house, with more empty
magenta above it. The same pixel art: 1-pixel dark outlines, every art pixel a sharp square block, no smooth shading, no
gradients, no shadow, nothing else in the picture.
```

Result of 41e: the villager unchanged (218 px); the building 3.23 V wide and 4.68 tall, the door 0.99 V, but two storeys:
an L-shaped upper storey on a full square ground floor, the notch at the front corner a flat stone terrace on top of it.

41f, on 41e:
```
Make the house ONE storey only and keep the villager, the pixel size, the view, the background and the footprint exactly
as they are. Remove the lower block and the flat stone terrace at the front corner: the square notch between the two
wings is open, empty ground, so the magenta background shows there, and the two inner walls of the L come down to the
ground on its two sides. Lower all the walls: the eaves of both wings are only 1.8 times the villager's height above the
ground (he would reach just over half way up a wall), with no second floor and no upper windows: one row of small arched
windows only. Keep the two red clay-tile roofs with their straight ridges meeting at a right angle above the back
corner, now 3.2 times his height above the ground, and the stone gable at the front end of each wing. Put the wooden
plank door at ground level in the inside corner of the L, a little taller than the villager.
```

Result of 41f: only the terrace turned into a hole showing the magenta; the ground floor stayed.

41g, on 39c:
```
Replace this house with a different building and keep the villager (same size, same place, same pose), the pixel size,
the 2:1 isometric view, the flat magenta background and the footprint (the same small square on the ground, with the
same left, right and front corners) exactly as they are. The new building has ONE storey only: an L-SHAPED house of grey
dressed stone in smooth cut blocks with a red clay-tile roof. Its walls are as high as the present stone ground floor
plus a little: the eaves are 1.8 times the villager's height above the ground, and there is no upper floor. Its two
wings run along the two BACK sides of the square footprint, each a little more than half the square's side wide, so the
inside corner of the L faces the viewer and a small open square notch, empty ground where the magenta background shows,
is left at the front corner. Each wing has its own steep red clay-tile roof with a straight ridge, 3.2 times the
villager's height above the ground; the two ridges meet at a right angle above the back corner, and each wing ends in a
stone gable at its front end. One wooden plank door at ground level in the inside corner of the L, a little taller than
the villager. One row of small arched windows. The same pixel art: 1-pixel dark outlines, every art pixel a sharp square
block, no smooth shading, no gradients, no shadow, nothing else in the picture.
```

Result of 41g: as 41e, a full square ground floor with a hole at the front corner and the L above it; the door up on the
upper floor.

### 41h. (3:4, Gemini, a new chat)
41c on a portrait 3:4 canvas (896 x 1200 on the page), the man asked at one sixth of the canvas height and the house at
three quarters.

Result of 41h: the villager 256 px (more than a fifth of the canvas height); the house 3.23 V wide and 2.56 tall (57 %),
the door about 0.65 V.

### 41i. (9:16, Gemini, a redraw of 39d asked in the same chat)
A redraw of the one-storey cottage 39d (88 %) that keeps everything but the building, so as to keep its size.
```
Create a NEW, separate image: redraw the one-storey thatched cottage picture above (the cottage with the villager, the
picture just before the two L-shaped houses) with everything kept exactly the same, the same canvas, the same villager
at the same size and place, the same pixel size, the same view, the same building size and footprint, and change only
the building's design. Do not edit or reuse the L-shaped house pictures: they are drawn too small. The new building, on
the cottage's small square footprint and as large as the cottage: an L-SHAPED one-storey stone house with a red
clay-tile roof, walls of grey dressed stone in smooth cut blocks, small arched windows. Its two wings run along the two
BACK sides of the square footprint, each wing a little more than half the footprint wide, so the inside corner of the L
faces the viewer and a small open square notch is left at the front corner, where the magenta background shows. Each
wing has its own steep straight roof ridge, as high above the ground as the cottage's ridge; the two ridges meet at a
right angle above the back corner, and each wing ends in a stone gable at its front end. Its walls are as high as the
cottage's walls. One wooden plank door at ground level in the inside corner of the L, as tall as the cottage's door, a
little taller than the man. Classic 2:1 isometric three-quarter view from above. 1-pixel dark outlines, limited palette,
no smooth shading, no gradients, no anti-aliased edges, light from the upper left. The walls stand directly on the
background: no ground patch, no grass, no shadow, no text, nothing else in the picture. Flat solid magenta #FF00FF
background with a clear magenta margin so nothing touches the canvas edge.
```

Result of 41i (2026-12-10): 39d's size kept, but not the L. The villager 240 px, as in 39d; the house 3.17 V wide and
3.97 tall (4.5 asked, 88 %; 39d 3.17 x 3.94), the door about 1.0 V. One storey of grey dressed stone with a red
clay-tile roof, but on a FULL square base: a cross-gabled roof with a gable over the front corner, and no notch. The
walls about 1.35-1.5 V at the corners (1.8 asked). The only tile-roofed house so far at about true size: a candidate if
the L is not needed.

**What batch 10 shows.** Gemini, like Antigravity, draws a house low against the villager, with a door about two thirds
of his height, unless corrected in a chat that holds its earlier pictures: in new chats the L-house came out at 57-78 %
of the asked height, a wider 3:4 canvas no better. In the chat with the earlier cottages, the slate house (40b) came out
at 92 % with a door as tall as the man, and the one-storey cottage (39d) at 88 % after one correction. A redraw of a
picture that is wrong only in size can come back unchanged (41b). The editor (41e-41g) keeps a picture's size and
villager, and so does a redraw of a picture of the right size (41i), but both also keep the built mass of the footprint
they start from: asked for a one-storey L, the editor kept a full ground floor and the redraw a full square base. Kept:
40b (now in the repo) and 39d, once downloaded. The tile house is still open: take 41i (88 %, a square cross-gabled
house, not an L), accept 41 (64 %), draw it at about 75 % and raise its walls in the importer (an edit of the drawn art,
so only with the owner's agreement), or try it again in Antigravity.

## Batch 11 (2026-12-11): the tile house, the town's pieces, building stages and small scenery in Gemini
The owner: image generation goes to Gemini ("ทำต่อส่วนเจนรูปก็ในเจมินายอะนะ", 2026-12-11). Gemini web in the app's
built-in browser, text only, all in the chat "Pixel Art Dragon Sheet", which holds the kept houses 40b and 39d and the
tile-house attempts 41, 41b and 41i. Measured on the page as in batch 10 (blob boxes keyed off the magenta, against the
villager; the art-pixel period by the phase alignment of colour edges). The page now holds each new 9:16 picture at
1530 x 2720 (768 x 1376 on 2026-12-10); on that scale the villager of this chat is 181 x 474-475 px, 58 art px tall
(the 240 px of batch 10 at twice the size), on a grid of about 8.1 px, and the buildings are on a grid of 8.5 px
(1.05x).

**Kept:** the tile house 41k, the well 42, the stall 43, the storehouse 44b and a house going up in three stages, 45-47.
The owner downloaded 42, 43, 44, 44b, 45, 46 and 47 on 2026-12-11 (Gemini's JPEGs, now 1530 x 2720, the size on the
page); they are committed under the file names in the headings below, saved as PNG with no other change, and each
measures as on the page (the same boxes to a pixel or two). The small scenery made after that download, 48c (berry
bushes and a stump), 49 (boulders and reeds) and 50 (a fence), the owner downloaded later the same evening; they are
committed the same way, and measure as on the page. 41k and 39d (batch 10) are still only in the Gemini chat.

### 41j. (9:16, Gemini, a redraw of 41i asked in the same chat)
41i has the size but a full square plan. This asks for a change of plan only, and names the wings by what the viewer
sees: the yard at the RIGHT corner, not a notch at the front corner as in 41-41i.
```
Create a NEW, separate image: redraw the grey stone house with the red clay-tile roof just above (the last picture) with
everything kept exactly the same: the same canvas, the same villager at the same size and place, the same pixel size,
the same view, the same footprint corners, the same wall height, the same roof height, the same materials and windows.
Change only the PLAN of the house: it is a full square now; make it an L by removing one quarter of it. Remove the
quarter of the house at the RIGHT corner of the footprint, walls and roof, down to the ground: there is now an open
square yard at the right corner, half the footprint wide and half deep, and the flat magenta background shows there.
What is left is an L of two wings, each half the footprint wide. The FRONT wing runs along the whole front-left side of
the footprint, from the left corner to the front corner: we see its long stone wall facing down-left, and at the front
corner its narrow end wall, a stone gable facing down-right. The BACK wing runs along the back-left side, behind the
yard: we see its stone wall facing down-right, set back behind the open yard, half the footprint long, with the wooden
plank door in it at ground level, a little taller than the man. Each wing has its own red clay-tile roof with a straight
ridge along the wing; the two ridges meet at a right angle above the left corner. The villager stays where he is, clear
of the house. 1-pixel dark outlines, limited palette, no smooth shading, no gradients, no anti-aliased edges, light from
the upper left. The walls stand directly on the background: no ground patch, no paving in the yard, no grass, no shadow,
no text, nothing else in the picture. Flat solid magenta #FF00FF background with a clear magenta margin so nothing
touches the canvas edge.
```

Result of 41j (2026-12-11): **the L at last, at 41i's size.** The villager 474 px; the house 3.03 V wide and 4.05 tall
(4.5 asked, 90 %; 41i 3.17 x 3.97). A front wing along the front-left side with two arched windows in its long wall and
a stone gable with one arched window facing down-right; a back wing behind an open yard at the right, the plank door
in its wall; two red clay-tile roofs meeting at a right angle; a pale plinth. The stone wall about 1.26 V at the front
corner below the eaves (1.8 asked). Only the door is low: about 0.85 V (380-402 px of planks).

### 41k. `41k-house-tile-204-cell.png` (9:16, Gemini, a redraw of 41j asked in the same chat)
```
Create a NEW, separate image: redraw the L-shaped stone house with the red clay-tile roof just above (the last picture)
with everything kept exactly the same: the same canvas, the same villager at the same size and place, the same pixel
size, the same view, the same L-shaped plan with the open yard at the right, the same walls, windows and roofs. Change
ONE thing only: the door. Measured against the man it is a little SHORTER than he is, so he could not walk through it.
Make the door taller: move its top edge up until it is just under the eaves of the roof above it, and keep its bottom on
the ground where it is. The door is then a little TALLER than the man: if he stood in the doorway, the top of the door
would be clearly above his head. Keep the door the same width or a little wider, dark wooden planks with a dark wooden
frame. Nothing else changes: no ground patch, no paving, no shadow, no text, flat solid magenta #FF00FF background.
```

Result of 41k (2026-12-11): **kept as the tile house, to be downloaded.** The same picture as 41j (the same blob
boxes: house 1434 x 1922 px, villager 181 x 474) with the door now 457-468 px of planks, about 1.0 V with its frame: its
top is under the eaves and its foot replaces the plinth. On its own grid the house is 168 art px wide and 225 tall; at
the people's scale (V = 58 art px) 176 by 235 (261 wanted), the footprint about 85 % of the 204 px cell, as 39d (83 %)
and 40b (89 %).

### 42. `42-well-204-cell.png` (9:16, Gemini, the same chat)
```
Create a NEW, separate image on the same TALL portrait 9:16 canvas, in the same pixel art style, with the same pixel
size, the same 2:1 isometric view and the same villager at the same size and the same place as in the house pictures
above. Do not edit or reuse the house pictures: this picture shows a different, SMALL object of the same medieval
village, drawn at TRUE SIZE next to the villager: a VILLAGE WELL. The well: a round ring wall of rough grey fieldstone,
1.6 m across on the outside, about as wide as the man is tall, and 0.9 m high, so its rim is at the height of the man's
waist; inside the ring only a dark opening. Two square wooden posts stand on opposite sides of the ring and carry a
small pitched roof of grey-brown wooden shingles over the opening. Between the posts a wooden windlass with a rope wound
round it, a crank handle at one end, and a wooden bucket hanging on the rope just above the rim. The eaves of the little
roof are 2.1 m above the ground, just above the man's head, and its ridge is 2.7 m above the ground, 1.6 times his
height. In the picture the whole well is about 1.3 times his height wide and 1.8 times his height tall: it is SMALL,
much smaller than the houses, and most of the canvas is empty magenta. The well stands in the middle of the canvas. The
villager stands where he stood in the house pictures, idle, facing down-right, with a clear magenta gap between him and
the well: no part of him overlaps it. The well stands directly on the background: no ground patch, no paving, no grass,
no puddle, no shadow. Pixel art: limited palette, 1-pixel dark outlines, every art pixel a sharp square block, no smooth
shading, no gradients, no anti-aliased edges, no blur. Light from the upper left. Nothing else in the picture: no text,
no frame. Flat solid magenta #FF00FF background with a clear magenta margin so nothing touches the canvas edge.
```

Result of 42 (2026-12-11): **kept (downloaded 2026-12-11).** The villager as in the house pictures (181 x 475 px, the
same place). The well 1.35 V wide and 1.94 tall (1.3 x 1.8 asked): a fieldstone ring about 1.0 V across with its rim
near half his height, two posts, a shingle roof, a windlass with rope, crank and bucket. 75 by 108 art px on its own
grid (8.5 px); 78 by 113 at the people's scale. The real-proportions table gives the well 3 m; drawn true, it is about
2.3 m across with its roof and 2.8 m to the ridge, so the table's width goes down when it is imported.

### 43. `43-market-stall-204-cell.png` (9:16, Gemini, the same chat)
```
Create a NEW, separate image on the same TALL portrait 9:16 canvas, in the same pixel art style, with the same pixel
size, the same 2:1 isometric view and the same villager at the same size and the same place as in the well picture
above. Do not edit or reuse the earlier pictures: this picture shows another SMALL object of the same medieval village,
drawn at TRUE SIZE next to the villager: a MARKET STALL. The stall: a plain wooden trestle counter 2.4 m long, 1 m deep
and 0.9 m high, so the counter top is at the height of the man's waist and the counter is about one and a half times as
long as the man is tall. Four square wooden corner posts carry a sloping cloth awning with broad red and white stripes
over the counter. The awning's low front edge is 2 m above the ground, just above the man's head, and its high back edge
is 2.5 m above the ground, 1.5 times his height. On the counter lie a few loaves of bread, a basket of red apples, a
round yellow cheese and two brown clay jugs. The long front of the counter faces down-right, toward the viewer; the
short end faces down-left. In the picture the whole stall is about 2 times his height wide and a little more than 2
times his height tall: it is SMALL, much smaller than the houses, and most of the canvas is empty magenta. The stall
stands in the middle of the canvas. The villager stands where he stood in the earlier pictures, idle, facing down-right,
with a clear magenta gap between him and the stall: no part of him overlaps it. The stall stands directly on the
background: no ground patch, no paving, no grass, no shadow, nothing on the ground beside it. Pixel art: limited
palette, 1-pixel dark outlines, every art pixel a sharp square block, no smooth shading, no gradients, no anti-aliased
edges, no blur. Light from the upper left. Nothing else in the picture: no text, no frame. Flat solid magenta #FF00FF
background with a clear magenta margin so nothing touches the canvas edge.
```

Result of 43 (2026-12-11): **kept (downloaded 2026-12-11).** The villager unchanged. The stall 1.62 V wide and 2.01 tall
(2 x a little over 2 asked): a trestle counter with bread, a basket of apples, a cheese and two jugs, four posts and a
red and white striped awning, low at the front (about his height; 2 m asked) and about 1.5 V at the back. 90 by 112 art
px on its own grid (8.5 px); 94 by 117 at the people's scale.

### 44. `44-storehouse-204-cell.png` (9:16, Gemini, a redraw of 40b asked in the same chat)
The storehouse is drawn one cell wide, like the houses, so it takes 40b's size: the largest building that fits the cell.
```
Create a NEW, separate image: redraw the TALL two-storey timber-framed house with the grey slate roof (a picture far
above in this chat: the tallest house, cream plaster between dark oak beams, with the villager in front of its right
corner) with everything kept exactly the same: the same canvas, the same villager at the same size and place, the same
pixel size, the same view, the same small square footprint and the same overall size, with walls as high and a roof
ridge as high as that house has. Change only what the building is: it becomes the village's STOREHOUSE, a big timber
barn, the largest building of the village. Its walls are dark brown vertical wooden planks between heavy oak posts, on a
low pale stone plinth, with no house windows and no upper floor. In the wall that faces down-right there is a large
double barn door of planks with iron strap hinges, one and a half times the man's height tall and wide enough for a
cart; high above it, under the eaves, a row of narrow ventilation slits. In the gable end that faces down-left, high up,
a small loft hatch with a wooden hoist beam and a hanging rope above it. A steep roof of red clay tiles, the same tiles
as on the L-shaped stone house above, with a straight ridge. The villager stands in front of the right corner as before,
with a clear magenta gap: no part of him overlaps the barn. 1-pixel dark outlines, limited palette, every art pixel a
sharp square block, no smooth shading, no gradients, no anti-aliased edges, light from the upper left. The walls stand
directly on the background: no ground patch, no grass, no cart, no barrels, no sacks, no shadow, no text, nothing else
in the picture. Flat solid magenta #FF00FF background with a clear magenta margin so nothing touches the canvas edge.
```

Result of 44 (2026-12-11): a good barn, the door low. The villager as in the other pictures of this batch (181 x 475
px), not 40b's. The barn 3.01 V wide and 4.77 tall (40b 3.27 x 5.50): dark plank walls with a mid-height rail on a pale
plinth, a double door with iron strap hinges, ventilation slits under the eaves, a loft hatch with a hoist beam and
rope in the gable, a steep red clay-tile roof; the wall about 2.2 V at the front corner. The door is 475 px, 1.0 V
(1.5 asked): it stops under the mid-height rail. Downloaded with the others on 2026-12-11; 44b replaces it.

### 44b. `44b-storehouse-204-cell.png` (9:16, Gemini, a redraw of 44 asked in the same chat)
```
Create a NEW, separate image: redraw the timber barn storehouse just above (the last picture) with everything kept
exactly the same: the same canvas, the same villager at the same size and place, the same pixel size, the same view, the
same footprint, the same plank walls, plinth, ventilation slits, loft hatch with its hoist beam and rope, and the same
red clay-tile roof. Change ONE thing only: the double barn door. Measured against the man it is only as tall as he is,
too low for a loaded cart. Make the door one and a half times the man's height tall: keep its bottom on the ground where
it is and move its top edge up, through the horizontal beam that runs across the wall at mid-height (that beam now stops
at the door posts on each side of the door), to half-way between that beam and the ventilation slits. Make the door a
little wider too. It stays a double door of dark planks with iron strap hinges and a heavy oak frame. Nothing else
changes: no ground patch, no cart, no shadow, no text, flat solid magenta #FF00FF background.
```

Result of 44b (2026-12-11): **kept as the storehouse (downloaded 2026-12-11).** The same picture as 44 (the same blob
boxes: barn 1428 x 2262 px, villager 182 x 475) with the door now 705 px, 1.48 V: it cuts the mid-height rail and ends
just below the ventilation slits. On its own grid the barn is 168 art px wide and 266 tall; at the people's scale 175 by
277, the footprint about 85 % of the 204 px cell.

### 45. `45-site-3-roof-frame-204-cell.png` (9:16, Gemini, a redraw of 39d asked in the same chat)
The three stages of a house going up (`site_1`-`site_3` in the importer), on the cottage's footprint. The last stage
first, as a redraw of the finished cottage; then each earlier stage as a redraw of the one before with one thing taken
away, so that the three share one footing.
```
Create a NEW, separate image: redraw the one-storey thatched COTTAGE (a picture far above in this chat: the small
cottage with cream plaster walls between dark oak beams and a thick straw thatched roof, with the villager in front of
its right corner) with everything kept exactly the same: the same canvas, the same villager at the same size and place,
the same pixel size, the same view, the same square footprint in the same place, the same wall height and the same roof
ridge height. Change only what we see of the building: it is the same cottage while it is still BEING BUILT, a bare
timber FRAME with no wall filling and no roof covering yet. On a knee-high footing of rough grey fieldstone that runs
all round the footprint stands the frame of the walls: squared oak corner posts, posts beside the door opening and the
window openings, horizontal beams at the top of the walls, and diagonal braces in the corners, all of fresh pale-brown
wood. Between the timbers the walls are open: through them we see the bare brown earth floor inside the footing and the
posts of the far walls. On top of the walls stands the complete frame of the roof: pairs of pale rafters at even spacing
rising to a straight ridge beam, tied by a few thin horizontal battens, with nothing on them: no thatch. Through the
open roof frame we see the rafters of the far slope. A wooden ladder leans against the top beam of the wall that faces
down-right. The villager stands in front of the right corner as before, with a clear magenta gap: no part of him
overlaps the frame. 1-pixel dark outlines, limited palette, every art pixel a sharp square block, no smooth shading, no
gradients, no anti-aliased edges, light from the upper left. Wherever there is no timber, stone or earth floor, the flat
magenta background shows, also through the open frame. No ground patch outside the footing, no grass, no tools, no
workers, no scaffolding, no shadow, no text, nothing else in the picture. Flat solid magenta #FF00FF background with a
clear magenta margin so nothing touches the canvas edge.
```

Result of 45 (2026-12-11): **kept as the third building stage (downloaded 2026-12-11).** The villager unchanged (182 x
474 px). A bare timber frame on a grey fieldstone footing: corner posts, door posts, top beams, braces, a full roof
frame of rafters, ridge beam and battens, an earth floor, a ladder; magenta shows through the frame. 3.09 V wide and
3.93 tall (39d is 3.96 tall): 171 by 219 art px on its own grid (8.5 px), 179 by 228 at the people's scale.

### 46. `46-site-2-wall-frame-204-cell.png` (9:16, Gemini, a redraw of 45 asked in the same chat)
```
Create a NEW, separate image: redraw the bare timber frame of the cottage just above (the last picture) with everything
kept exactly the same: the same canvas, the same villager at the same size and place, the same pixel size, the same
view, the same grey fieldstone footing, the same brown earth floor inside it, the same wall frame of posts, top beams
and corner braces in the same places, and the same ladder. Change ONE thing only: this is an EARLIER stage of the same
building, and the roof frame is not there yet. Remove the whole roof frame: all the rafters, the ridge beam, the battens
and the two triangular gable frames at the ends. The building now ends at the horizontal beams that lie on top of the
wall posts; above those beams there is only the flat magenta background. Put nothing in the roof's place. The ladder
still leans against the top beam of the wall that faces down-right. Nothing else changes: no ground patch outside the
footing, no tools, no workers, no shadow, no text, flat solid magenta #FF00FF background, also through the open frame.
```

Result of 46 (2026-12-11): **kept as the second building stage (downloaded 2026-12-11).** The wall frame of 45 alone, on
the same footing (the same lower edge to a pixel, 1423 px wide where 45 is 1466 with its eaves), the ladder, the
villager unchanged. 3.00 V wide and 2.84 tall: 166 by 158 art px on its own grid, 174 by 164 at the people's scale.

### 47. `47-site-1-footing-204-cell.png` (9:16, Gemini, a redraw of 46 asked in the same chat)
```
Create a NEW, separate image: redraw the wall frame of the cottage just above (the last picture) with everything kept
exactly the same: the same canvas, the same villager at the same size and place, the same pixel size, the same view, the
same grey fieldstone footing in the same place with its door gap, and the same brown earth floor inside it. Change ONE
thing only: this is the FIRST stage of the same building, and no timber stands yet. Remove the whole wall frame: every
post, every top beam, every brace, and the ladder. Only the knee-high stone footing with the earth floor inside is left.
On the earth floor inside the footing lie the building materials, low and neatly stacked: one stack of squared
pale-brown timber beams, about as long as the man is tall and knee-high, and beside it a small heap of grey fieldstones.
Nothing is taller than the man's waist. Above the footing there is only the flat magenta background. Nothing else
changes: no ground patch outside the footing, no tools, no workers, no shadow, no text, flat solid magenta #FF00FF
background.
```

Result of 47 (2026-12-11): **kept as the first building stage (downloaded 2026-12-11).** The footing of 46 alone (the
same box below: 1423 px wide, the same lower edge), with a door gap, an earth floor, a stack of beams and a heap of
fieldstones; the villager unchanged. 3.00 V wide and 1.90 tall: 166 by 106 art px on its own grid, 174 by 110 at the
people's scale. The footing is drawn thicker than a house's plinth and stands about 0.5 V high at the front corner.

### 48. (9:16, Gemini, the same chat)
Small scenery at the people's scale: `berry_full`, `berry_bare` and `stump` in the importer.
```
Create a NEW, separate image on the same TALL portrait 9:16 canvas, in the same pixel art style, with the same pixel
size, the same 2:1 isometric view and the same villager at the same size and the same place as in the well picture
above. Do not edit or reuse the earlier pictures. This picture shows THREE SMALL separate objects from the countryside
around the village, drawn at TRUE SIZE next to the villager, one above the other down the middle of the canvas, with
wide gaps of magenta between them, none touching another: 1. At the top: a wild BERRY BUSH full of fruit: a round,
dense, dark green leafy bush, 1.3 m tall, so it reaches the man's chest (three quarters of his height), and 1.6 m
across, about as wide as the man is tall, dotted all over with clusters of ripe red berries. 2. In the middle: the SAME
bush after picking, drawn again at the same size and with the same shape: the same leaves but no berries at all, a
little thinner, so that a few brown twigs show. 3. At the bottom: a TREE STUMP of a felled oak: a short thick trunk cut
flat, 0.65 m tall, so it reaches just above the man's knee, and 0.9 m across, with pale cut wood and rings on top, dark
bark, and thick roots spreading at its foot. The villager stands where he stood in the earlier pictures, idle, facing
down-right; no object touches or overlaps him. Each object stands directly on the background: no ground patch, no
grass, no soil, no shadow. Pixel art: limited palette, 1-pixel dark outlines, every art pixel a sharp square block, no
smooth shading, no gradients, no anti-aliased edges, no blur. Light from the upper left. Nothing else in the picture: no
text, no labels, no numbers, no frame. Flat solid magenta #FF00FF background with a clear magenta margin so nothing
touches the canvas edge.
```

Result of 48 (2026-12-11): good, and closer to the request than it first measured. The villager unchanged; all three
objects on the buildings' grid (8.48 px). Two bushes of one size and shape, 630 x 544 px (74 by 64 art px), one with
red berries, one without and with twigs showing; a stump 511 x 383 px (60 by 45) with a pale ringed top and spreading
roots. A box's height is not the object's height here: a round object seen from above shows half its footprint's depth
below its base centre (a quarter of its width in this view). Less that, the bush is about 1.4 m tall (1.3 asked) and
2.3 m across (1.6 asked), and the stump's top about 0.7 m above the ground (0.65 asked), its trunk 0.9 m across.

### 48b. (9:16, Gemini, a redraw of 48 asked in the same chat; not kept)
Asked on the first, wrong reading of 48's boxes (bush 1.15 V, stump 0.81 V tall).
```
Create a NEW, separate image: redraw the picture just above (the two berry bushes and the tree stump) with everything
kept exactly the same: the same canvas, the same villager at the same size and place, the same pixel size, the same
view, the same three objects in the same order and the same style. Change ONE thing only: the size of the three objects
against the man. They are too big. The bush with berries is now taller than the man; a berry bush is only chest-high.
Draw BOTH bushes at two thirds of their present size, so that each is three quarters of the man's height tall and about
as wide as the man is tall; the two bushes stay the same size and shape as each other, one with red berries and one
without. The stump is now nearly as tall as the man's chest; a stump is only knee-high. Draw the stump at half its
present size, so that its flat top is just above the man's knee and it is half the man's height wide with its roots.
Keep the art pixels as big as the villager's pixels: the smaller objects are made of fewer pixels, not of finer pixels.
Each object stays on its own with wide magenta gaps: no ground patch, no grass, no shadow, no text, flat solid magenta
#FF00FF background.
```

Result of 48b (2026-12-11): **not kept: the tool shrank the drawing.** The bushes 512 x 438 px and the stump 378 x 279,
but with the same number of art pixels as in 48: their grid went from 8.48 px to 6.9 and 6.3, finer than the
villager's 8.1. "Fewer pixels, not finer pixels" was not followed.

### 48c. `48c-berry-bushes-stump-204-cell.png` (9:16, Gemini, a redraw of 48 asked in the same chat)
```
Create a NEW, separate image: redraw the EARLIER picture of the two berry bushes and the tree stump (the one before the
last picture: the one where the bushes are BIGGER, each bush wider than the man is tall) with everything kept exactly
the same as in that earlier picture: the same canvas, the same villager at the same size and place, the same big art
pixels as in the house pictures, the same view, the same two big bushes at the same size and in the same places, and the
stump in the same place. Change ONE thing only: the stump was cut too high. Saw off its upper part: remove the top half
of the trunk, so that the flat cut top with its pale rings now lies at the height of the man's knee. The thick spreading
roots at its foot stay exactly as they are, at the same size and with the same pixels. The stump is now low and wide:
about as wide as before and half as tall. Do not make anything smaller by shrinking it: only the trunk is shorter.
Nothing else changes: no ground patch, no grass, no shadow, no text, flat solid magenta #FF00FF background.
```

Result of 48c (2026-12-11): **kept** (48 is as good, with a taller stump). 48 again on the 8.48 px
grid: the bushes in the same boxes (630 x 544 and 630 x 545 px), the stump 511 x 324 px, its trunk 7 art px shorter
and its top about 0.5 m above the ground, knee-high. Bush 74 by 64 art px on its own grid, 77 by 67 at the people's
scale; stump 60 by 38, and 63 by 40.

### 49. `49-boulders-reeds-204-cell.png` (9:16, Gemini, the same chat)
`boulders` and `reeds` in the importer.
```
Create a NEW, separate image on the same TALL portrait 9:16 canvas, in the same pixel art style, with the same big art
pixels, the same 2:1 isometric view and the same villager at the same size and the same place as in the picture of the
berry bushes above. Do not edit or reuse the earlier pictures. This picture shows TWO separate objects from the
countryside, drawn at TRUE SIZE next to the villager, one above the other down the middle of the canvas, with a wide gap
of magenta between them: 1. At the top: a group of BOULDERS: three grey granite boulders leaning together, with flat
facets, a few cracks and a little green moss; the biggest is 2 m tall, a little taller than the man, and the two others
reach his chest and his waist; the whole group is 3 m across, a little less than twice the man's height. 2. At the
bottom: a clump of REEDS from a lake shore: a dense tuft of tall green reed stalks and narrow leaves with brown cattail
heads, 1.8 m tall, as tall as the man, and 1.5 m across at its widest; the stalks stand straight up from a narrow base
and fan out a little at the top. The villager stands where he stood, idle, facing down-right; no object touches or
overlaps him. Each object stands directly on the background: no ground patch, no grass, no soil, no water, no shadow.
Pixel art: limited palette, 1-pixel dark outlines, every art pixel a sharp square block, no smooth shading, no
gradients, no anti-aliased edges, no blur. Light from the upper left. Nothing else in the picture: no text, no labels,
no frame. Flat solid magenta #FF00FF background with a clear magenta margin so nothing touches the canvas edge.
```

Result of 49 (2026-12-11): **kept.** The villager unchanged; both objects on the 8.5 px grid. Four
mossy grey boulders in a group, 834 x 782 px (98 by 92 art px): 3.0 m across as asked, the biggest about 2 m tall. A
clump of cattails, 586 x 765 px (69 by 90): about 2.1 m across and 2.6 m tall (1.5 and 1.8 asked), the heads above the
man's head, as real cattails stand.

### 50. `50-fence-204-cell.png` (9:16, Gemini, the same chat)
`fence` in the importer: one piece along a cell's edge, mirrored for the other direction.
```
Create a NEW, separate image on the same TALL portrait 9:16 canvas, in the same pixel art style, with the same big art
pixels, the same 2:1 isometric view and the same villager at the same size and the same place as in the picture of the
boulders and reeds above. Do not edit or reuse the earlier pictures. This picture shows ONE small object from the fields
around the village, drawn at TRUE SIZE next to the villager: a piece of wooden FENCE. It is a straight run of rustic
split-rail fence in the same isometric view, running along the ground from the upper left down to the lower right at the
2:1 isometric slope (for every two pixels to the right it goes one pixel down). Four upright posts of rough dark wood,
1.1 m tall, so their tops are between the man's waist and his chest, joined by two horizontal rails of paler split wood.
The run is 3.7 m long, a little more than twice the man's height: in the picture its two end posts are 1.75 times the
man's height apart from left to right, and the right end stands lower than the left end by half that distance. Both end
posts are complete, so that pieces can be set end to end. The fence stands in the middle of the canvas, most of which is
empty magenta. The villager stands where he stood, idle, facing down-right; the fence does not touch or overlap him. The
fence stands directly on the background: no ground patch, no grass, no soil, no shadow. Pixel art: limited palette,
1-pixel dark outlines, every art pixel a sharp square block, no smooth shading, no gradients, no anti-aliased edges, no
blur. Light from the upper left. Nothing else in the picture: no text, no labels, no frame. Flat solid magenta #FF00FF
background with a clear magenta margin so nothing touches the canvas edge.
```

Result of 50 (2026-12-11): **kept; longer than asked.** The villager unchanged; the fence on the 8.5
px grid. Four posts and two rails running down to the right at the 2:1 slope (569 px down over 1,150 across). The posts
are 314-322 px tall, 0.66-0.68 V (1.1 m, as asked). The end posts are 2.42 V apart (1.75 asked): three bays of 400,
350 and 400 px, 47, 41 and 47 art px. A cell's edge is 102 px across at the people's scale, about 2.2 bays, so the
importer lays a fence by bays (post to post), not one piece per cell edge.

### 51. (asked as 16:9; Gemini, the same chat; not kept)
A whole field cell: 204 x 102 px is wider than the 9:16 canvas of this chat at the people's scale, so a wide canvas was
asked for.
```
Create a NEW, separate image, this time on a WIDE landscape 16:9 canvas (the earlier pictures were tall), in the same
pixel art style, with the same big art pixels, the same 2:1 isometric view and the same villager. The villager is drawn
exactly as before, with the same number of art pixels: on this wide canvas he is one third of the canvas height tall,
and he stands at the lower right, idle, facing down-right. The picture shows ONE square FIELD PLOT of ripe wheat, drawn
at TRUE SIZE next to him. The plot is a square patch of farmland which the isometric view shows as a diamond (a rhombus
exactly twice as wide as it is tall): it is three and a half times the man's height wide from its left corner to its
right corner, and half that from its top corner to its bottom corner. The whole diamond is covered by a dense stand of
ripe golden wheat in straight rows that run parallel to the diamond's upper-left edge; the wheat is 0.65 m tall, so it
reaches just above the man's knee, with heavy pale ears, and between the rows a little dark brown soil shows. The four
edges of the plot are straight and clean and the wheat stops exactly at them, so that plots can be set side by side. The
plot lies in the left and middle of the canvas; the villager stands clear of it with a magenta gap. Nothing beyond the
plot: no other ground, no grass, no fence, no path, no tools, no shadow. Pixel art: limited palette, 1-pixel dark
outlines, every art pixel a sharp square block, no smooth shading, no gradients, no anti-aliased edges, no blur. Light
from the upper left. No text, no labels, no frame. Flat solid magenta #FF00FF background with a clear magenta margin so
nothing touches the canvas edge.
```

Result of 51 (2026-12-11): **not kept: another scale.** The canvas stayed 9:16 (1530 x 2720: the chat's ratio setting
decides, not the prompt), and to fit the plot the tool drew another, smaller villager: 250 px tall on a 5.66 px grid,
44 art px. The plot is a clean diamond of ripe wheat on a thin soil edge, 1418 x 828 px, 250 by 146 art px, 5.7 of that
villager's heights wide (3.5 asked), the wheat about 0.4 of his height. So a whole cell does not fit this chat's canvas
at the people's scale, as reckoned. Its art pixels could be used one to one as a wheat texture (a 204 x 102 px cell cut
from the middle; the wheat is then about 0.5 m against the 58 px villager), which is the importer's choice, not a kept
sprite.

**What batch 11 shows.**
- A redraw that names one thing to change keeps the rest of the picture (41k and 44b have their parents' blob boxes to
  the pixel). The door that a size complaint did not move (41b) moved when the prompt said where its top edge goes: up
  to the eaves, through the beam.
- A change of plan worked once the part to remove was named by its corner and each wing by what the viewer sees of it
  (41j). Batch 10's prompts all put the two wings along the back sides with a notch at the front corner, a shape that
  opens toward the viewer; this one is a gable-fronted wing with a yard beside it.
- A new small subject asked for "on the same canvas ... the same villager at the same size and the same place" comes
  with the villager's box unchanged and on the buildings' grid (42, 43): this chat's villager now sets the scale for
  further pieces.
- Taking things away works as well as changing them: 46 and 47 keep 45's footing to the pixel. A subject with open
  parts (a frame) came with clean magenta between its timbers.
- Asking for a drawn object to be smaller makes the tool shrink the drawing, with finer art pixels (48b). Size is set
  in the first request, or by taking a part away (48c's trunk).
- A box is not a size for a low, wide object: its height in the picture includes half the depth of its footprint. Read
  the height of a bush, a stump or a rock off the picture.
- Still in the chat only: 41k, the later of the two L-shaped stone houses with the red tile roof (its door reaches the
  eaves); and 39d, the thatched cottage with the villager, the last cottage before the tile-roofed houses begin. (The
  owner's downloads also hold 48, 48b and 51, which are not kept and not in the repository.)
- Still to draw at this scale: the crops and the ground cells. A 204 x 102 px diamond is wider than this chat's canvas
  (about 180 art px across), and a prompt does not change the canvas (51), so they need another layout: plants and
  ground texture that the renderer repeats, or the chat's ratio set to 16:9 with the villager's size checked. The game
  draws neither `04-town.png`'s dock (the importer cuts it; nothing uses it) nor its hay cart.

## Batch 12 (2026-12-11): field plots and ground cells on a 16:9 canvas in Gemini

A whole 204 x 102 px cell is wider than the 9:16 canvas of batch 11 at the people's scale, and a prompt does not change
the canvas (51). The ratio is a setting of the chat's prompt box (the button "aspect ratio" beside the style menu: 1:1,
9:16, 3:4, 4:3, 16:9). Set to 16:9 it gives 2720 x 1530 px pictures in the same chat ("Pixel Art Dragon Sheet"), on the
same 8.5 px grid as batch 11's buildings and scenery: 320 x 180 art px, enough for one cell and the villager. All of
batch 12 is drawn with that setting, text only; it stays at 16:9 until someone sets it back.

**What the layout gives.** The tool draws the plot as a diamond 1888 px wide and 978 px tall, 222 by 115 art px on the
8.5 px grid, where 204 by 102 was asked (3.5 villager heights wide, half that tall). It is a little steeper than 2:1 and
the same above and below: its side tips are at y 888, its upper corner at (1360, 399) and its lower corner at (1360,
1377). The villager is 425 px tall, 50 art px, where 58 was asked. So sizes in batch 12 are read in art px on the
picture's own grid, not against the villager in it. Asked to draw the picture again with one thing changed, the tool
keeps the diamond and the villager to within a pixel or two through the whole batch (the plot x 416-2303 with its lower
corner at y 1376-1377; the villager x 2251-2414, y 951-1377), so one cut serves every picture: a 204 x 102 px cell at
one art px per game px, from the lower corner upward for the crops (the front rim and the stalks' feet stay) and from
the middle for flat ground. A true 2:1 cell of 204 x 102 art px lies wholly inside the drawn diamond. The drawn edges
rise 0.518 px per px; the furrows and the seedling rows (55, 54) rise about 0.508, nearer a true 2:1 edge (0.5): under 1
art px of drift along one edge of a cell.

The boxes below are read off the stored files with one test for the background (red and blue over 170, green under 110);
for the pictures that are still only in the chat they are read in the page, which gives the same boxes to a pixel or
two.

### 52. `52-crop-ripe-204-cell.png` (16:9, Gemini)
```
Create a NEW, separate image. Its canvas is now WIDE, landscape 16:9 (the earlier pictures were tall). Same pixel art
style, the same big art pixels, the same 2:1 isometric view and the same villager as in the tall pictures of this chat.
The villager is drawn exactly as before, with the same number of art pixels (58 art pixels tall): on this wide canvas
that makes him a little less than one third of the canvas height. He stands at the lower right, idle, facing down-right.
The picture shows ONE square FIELD PLOT of ripe wheat, drawn at TRUE SIZE next to him. The plot is a square patch of
farmland which the isometric view shows as a diamond (a rhombus exactly twice as wide as it is tall): it is three and a
half times the man's height wide from its left corner to its right corner, and half that from its top corner to its
bottom corner. The whole diamond is covered by a dense stand of ripe golden wheat in straight rows that run parallel to
the diamond's upper-left edge; the wheat is 0.65 m tall, so it reaches just above the man's knee, with heavy pale ears,
and between the rows a little dark brown soil shows. The four edges of the plot are straight and clean and the wheat
stops exactly at them, so that plots can be set side by side. The plot lies in the left and middle of the canvas; the
villager stands clear of it with a magenta gap. Nothing beyond the plot: no other ground, no grass, no fence, no path,
no tools, no shadow. Pixel art: limited palette, 1-pixel dark outlines, every art pixel a sharp square block, no smooth
shading, no gradients, no anti-aliased edges, no blur. Light from the upper left. No text, no labels, no frame. Flat
solid magenta #FF00FF background with a clear magenta margin so nothing touches the canvas edge.
```

Result of 52 (2026-12-11): **kept (downloaded 2026-12-11).** 2720 x 1530 px, on the 8.5 px grid. The plot's blob is 1888
x 1131 px (x 416-2303, y 246-1376): the diamond of the layout note with a thin dark soil rim along its two front edges,
and the wheat standing 18 art px above the diamond's upper corner (y 246 against y 399 on the bare tiles), a little over
0.5 m at 34 px a metre (0.65 m asked). Dense golden ears in rows, clean straight edges. The villager is 162 x 425 px, 50
art px tall on the same grid, clear of the plot at the lower right.

### 53. `53-crop-tall-204-cell.png` (16:9, Gemini, the same picture with the crop changed)
```
Good. Draw this last picture again and change ONLY the crop. Everything else stays exactly as it is: the same wide 16:9
canvas, the same plot with its four corners in the same places and the same thin dark soil rim along its two front
edges, the same villager in the same place at the same size, the same pixel art style with the same big art pixels, the
same magenta background. The wheat is now HALF GROWN AND GREEN: a dense stand of fresh green wheat, two thirds as tall
as the ripe wheat was (it reaches the middle of the man's shin), thin green blades with small pale green ears just
forming, no gold and no yellow anywhere, in the same straight rows, with a little more dark brown soil showing between
the rows than before. The stand covers the whole diamond and stops exactly at its four straight edges. Nothing else in
the picture. Pixel art: limited palette, 1-pixel dark outlines, every art pixel a sharp square block, no smooth shading,
no gradients, no anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF background.
```

Result of 53 (2026-12-11): **kept (downloaded 2026-12-11).** The same diamond and villager (the plot x 416-2303, its
lower corner at y 1376; the villager 162 x 426 px in the same place). The blob is 1097 px tall, 34 px less than 52's:
the green stand is 14 art px above the upper corner, about three quarters of the ripe wheat's height (two thirds asked).
Green blades and pale green ears, no yellow.

### 54. `54-crop-young-204-cell.png` (16:9, Gemini, the same picture with the crop changed)
```
Good. Draw this picture once more and again change ONLY the crop. Everything else stays exactly as it is: the same wide
16:9 canvas, the same plot with its four corners in the same places and the same thin dark soil rim along its two front
edges, the same villager in the same place at the same size, the same pixel art style with the same big art pixels, the
same magenta background. The wheat has now JUST COME UP: the whole diamond is dark brown tilled soil with shallow
furrows, and on it stand straight rows of short bright green seedlings, small tufts of two or three thin blades each,
only ankle-high (one fifth as tall as the ripe wheat was), with broad strips of bare brown soil between the rows, so
that the plot reads as brown earth with thin green lines. The rows run parallel to the diamond's upper-left edge, as
before. The soil covers the whole diamond and stops exactly at its four straight edges. Nothing else in the picture.
Pixel art: limited palette, 1-pixel dark outlines, every art pixel a sharp square block, no smooth shading, no
gradients, no anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF background.
```

Result of 54 (2026-12-11): **kept (downloaded 2026-12-11).** The same diamond and villager again. The blob is 979 px
tall, the bare diamond's height: tilled brown soil in furrows with rows of green seedling tufts, which do not rise above
the upper corner.

### 55. `55-ground-farmland-204-cell.png` (16:9, Gemini, the same picture as a ground tile)
```
Good. Now the same picture as a GROUND TILE. Everything stays exactly as it is: the same wide 16:9 canvas, the same
diamond with its four corners in the same places, the same villager in the same place at the same size, the same pixel
art style with the same big art pixels, the same magenta background. The diamond is now FLAT GROUND with nothing
standing on it: BARE TILLED FARMLAND, dark brown ploughed soil in straight shallow furrows that run parallel to the
diamond's upper-left edge, lighter brown ridges and darker furrow lines, a few small clods and pebbles, no plants at
all. The texture is even over the whole diamond and runs unchanged right up to its four straight edges: no rim, no
border, no outline, no darker or lighter band along the edges, no thickness and no side faces, because the tile will be
laid side by side with copies of itself. Nothing else in the picture. Pixel art: limited palette, every art pixel a
sharp square block, no smooth shading, no gradients, no anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF
background.
```

Result of 55 (2026-12-11): **kept (downloaded 2026-12-11).** The diamond alone, flat, 1888 x 979 px (x 416-2303, y
399-1377), with no rim and no side faces; the villager as before. Brown furrow bands with clods and a few pebbles. At
full size the bands read a little like planks, at the game's scale as tilled soil.

### 56. `56-ground-grass-a-204-cell.png` (16:9, Gemini, the same picture with another ground)
```
Good. The same picture again with another ground. Everything stays exactly as it is: the same wide 16:9 canvas, the same
diamond with its four corners in the same places, the same villager in the same place at the same size, the same pixel
art style with the same big art pixels, the same magenta background. The diamond is now SHORT MEADOW GRASS seen from
above: an even carpet of mid-green grass made of small blade tufts in three close greens, with a few slightly lighter
and slightly darker patches so that it does not look flat, and nothing else: no flowers, no stones, no bare soil, no
path. The texture is even over the whole diamond and runs unchanged right up to its four straight edges: no rim, no
border, no outline, no darker or lighter band along the edges, no thickness and no side faces, because the tile will be
laid side by side with copies of itself. Nothing else in the picture. Pixel art: limited palette, every art pixel a
sharp square block, no smooth shading, no gradients, no anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF
background.
```

Result of 56 (2026-12-11): **kept (downloaded 2026-12-11).** The same flat diamond (1888 x 979 px). Meadow grass in
small blade tufts with a few lighter patches, nothing else on it.

### 57. `57-ground-grass-b-204-cell.png` (16:9, Gemini, the same picture with another ground)
```
Good. The same picture again with a second kind of grass. Everything stays exactly as it is: the same wide 16:9 canvas,
the same diamond with its four corners in the same places, the same villager in the same place at the same size, the
same pixel art style with the same big art pixels, the same magenta background. The diamond is now MEADOW GRASS WITH
WILDFLOWERS seen from above: the same mid-green grass carpet as in the last picture, in the same greens, but with other
tufts and patches, and scattered over it about fifteen tiny wildflowers, single white and yellow dots one or two art
pixels wide, and a few clover leaves; no stones, no bare soil, no path. The texture is even over the whole diamond and
runs unchanged right up to its four straight edges: no rim, no border, no outline, no darker or lighter band along the
edges, no thickness and no side faces, because the tile will be laid side by side with other grass tiles. Nothing else
in the picture. Pixel art: limited palette, every art pixel a sharp square block, no smooth shading, no gradients, no
anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF background.
```

Result of 57 (2026-12-11): **kept, to be downloaded.** The same flat diamond and villager (read in the page: the plot x
417-2302, y 400-1376). The grass of 56 with white and yellow flower dots scattered over it and a few clover leaves.

### 58. `58-ground-grass-c-204-cell.png` (16:9, Gemini, the same picture with another ground)
```
Good. The same picture again with a third kind of grass. Everything stays exactly as it is: the same wide 16:9 canvas,
the same diamond with its four corners in the same places, the same villager in the same place at the same size, the
same pixel art style with the same big art pixels, the same magenta background. The diamond is now ROUGH GRASS seen from
above: the same mid-green grass carpet in the same greens, but rougher, with about ten taller darker tufts, a few dry
yellowish blades and four or five small grey pebbles lying in it; no flowers, no bare soil, no path. The texture is even
over the whole diamond and runs unchanged right up to its four straight edges: no rim, no border, no outline, no darker
or lighter band along the edges, no thickness and no side faces, because the tile will be laid side by side with other
grass tiles. Nothing else in the picture. Pixel art: limited palette, every art pixel a sharp square block, no smooth
shading, no gradients, no anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF background.
```

Result of 58 (2026-12-11): **kept, to be downloaded.** The same flat diamond and villager (read in the page: the plot x
417-2302, y 400-1376). Rougher grass: taller dark tufts, dry yellowish blades and a few small grey pebbles.

### 59. `59-ground-forest-204-cell.png` (16:9, Gemini, the same picture with another ground)
```
Good. The same picture again with another ground. Everything stays exactly as it is: the same wide 16:9 canvas, the same
diamond with its four corners in the same places, the same villager in the same place at the same size, the same pixel
art style with the same big art pixels, the same magenta background. The diamond is now FOREST FLOOR seen from above:
dark, shaded ground under trees, a carpet of dark green moss and low undergrowth mixed with brown fallen leaves, a few
twigs and small fern leaves, clearly darker and browner than the meadow grass; no tree trunks, no stumps, no stones
bigger than a pebble, no path. The texture is even over the whole diamond and runs unchanged right up to its four
straight edges: no rim, no border, no outline, no darker or lighter band along the edges, no thickness and no side
faces, because the tile will be laid side by side with copies of itself. Nothing else in the picture. Pixel art: limited
palette, every art pixel a sharp square block, no smooth shading, no gradients, no anti-aliased edges, no blur. No text.
Flat solid magenta #FF00FF background.
```

Result of 59 (2026-12-11): **kept (downloaded 2026-12-11).** The same flat diamond (1888 x 978 px, y 400-1377). Dark
brown ground with fallen leaves, twigs, moss patches and small ferns, clearly darker and browner than the grass.

### 60. `60-ground-rock-204-cell.png` (16:9, Gemini, the same picture with another ground)
```
Good. The same picture again with another ground. Everything stays exactly as it is: the same wide 16:9 canvas, the same
diamond with its four corners in the same places, the same villager in the same place at the same size, the same pixel
art style with the same big art pixels, the same magenta background. The diamond is now BARE ROCK seen from above: flat
ground of weathered grey stone, large irregular slabs in three close greys with darker cracks between them, a few small
loose stones, and a little dull green lichen in some of the cracks; no grass, no soil, no boulders or rocks standing up,
nothing taller than a pebble. The texture is even over the whole diamond and runs unchanged right up to its four
straight edges: no rim, no border, no outline, no darker or lighter band along the edges, no thickness and no side
faces, because the tile will be laid side by side with copies of itself. Nothing else in the picture. Pixel art: limited
palette, every art pixel a sharp square block, no smooth shading, no gradients, no anti-aliased edges, no blur. No text.
Flat solid magenta #FF00FF background.
```

Result of 60 (2026-12-11): **kept (downloaded 2026-12-11).** The same flat diamond (1888 x 978 px). Grey slabs with dark
cracks, small loose stones and a little lichen. It reads as cracked flat rock, close to flagstones.

### 61. `61-ground-snow-204-cell.png` (16:9, Gemini, the same picture with another ground)
```
Good. The same picture again with another ground. Everything stays exactly as it is: the same wide 16:9 canvas, the same
diamond with its four corners in the same places, the same villager in the same place at the same size, the same pixel
art style with the same big art pixels, the same magenta background. The diamond is now SNOW seen from above: a blanket
of white snow lying on flat ground, white with pale blue-grey shading in a few low soft drifts and hollows, a scatter of
tiny pale blue specks, and three or four dry grass tips poking through; no rocks, no bare soil, no footprints, no ice.
It must stay clearly white and clearly different from the magenta background. The texture is even over the whole diamond
and runs unchanged right up to its four straight edges: no rim, no border, no outline, no darker or lighter band along
the edges, no thickness and no side faces, because the tile will be laid side by side with copies of itself. Nothing
else in the picture. Pixel art: limited palette, every art pixel a sharp square block, no smooth shading, no gradients,
no anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF background.
```

Result of 61 (2026-12-11): **kept (downloaded 2026-12-11).** The same flat diamond (1888 x 978 px, y 399-1376). White
snow with pale blue-grey drifts, tiny specks and three dry grass tufts. The blob has as many pixels as the other tiles'
(930,365; they have 929,373 to 932,448), so the background test takes no snow.

### 62. `62-ground-shallow-204-cell.png` (16:9, Gemini, the same picture with another ground)
```
Good. The same picture again with another ground. Everything stays exactly as it is: the same wide 16:9 canvas, the same
diamond with its four corners in the same places, the same villager in the same place at the same size, the same pixel
art style with the same big art pixels, the same magenta background. The diamond is now SHALLOW WATER seen from above:
calm, clear, light turquoise-blue water lying flat, the pale sandy bottom showing through in a few lighter patches,
short lighter wavy ripple lines scattered evenly over it and a few tiny white glints; no big waves, no foam, no shore,
no rocks, no plants, no fish. The texture is even over the whole diamond and runs unchanged right up to its four
straight edges: no rim, no border, no outline, no darker or lighter band along the edges, no thickness and no side
faces, because the tile will be laid side by side with copies of itself. Nothing else in the picture. Pixel art: limited
palette, every art pixel a sharp square block, no smooth shading, no gradients, no anti-aliased edges, no blur. No text.
Flat solid magenta #FF00FF background.
```

Result of 62 (2026-12-11): **kept (downloaded 2026-12-11).** The same flat diamond (1888 x 978 px, y 399-1376). Light
turquoise water with white ripple lines and pale sandy patches showing through.

### 63. `63-ground-deep-204-cell.png` (16:9, Gemini, the same picture with another ground)
```
Good. The same picture again with another ground. Everything stays exactly as it is: the same wide 16:9 canvas, the same
diamond with its four corners in the same places, the same villager in the same place at the same size, the same pixel
art style with the same big art pixels, the same magenta background. The diamond is now DEEP WATER seen from above:
dark, deep blue water lying flat, much darker and bluer than the shallow water of the last picture, no bottom showing,
with short slightly lighter blue wavy ripple lines scattered evenly over it in the same way as before and only a few
tiny pale glints; no big waves, no foam, no shore, no rocks, no plants, no fish. The texture is even over the whole
diamond and runs unchanged right up to its four straight edges: no rim, no border, no outline, no darker or lighter band
along the edges, no thickness and no side faces, because the tile will be laid side by side with copies of itself.
Nothing else in the picture. Pixel art: limited palette, every art pixel a sharp square block, no smooth shading, no
gradients, no anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF background.
```

Result of 63 (2026-12-11): **kept (downloaded 2026-12-11).** The same flat diamond with its side tips one art px further
out (1904 x 978 px, x 408-2311, y 399-1376). Dark blue water with lighter ripple lines, no bottom showing.

### 64. (a path; Gemini, the same chat; no picture)
```
Good. The same picture again with another ground. Everything stays exactly as it is: the same wide 16:9 canvas, the same
diamond with its four corners in the same places, the same villager in the same place at the same size, the same pixel
art style with the same big art pixels, the same magenta background. The diamond is now a TRODDEN DIRT PATH seen from
above: hard-packed pale brown earth worn flat by feet and carts, lighter and yellower than the dark ploughed farmland,
in three close light browns with a few slightly darker worn patches, scattered small pebbles and a few tiny dry grass
tufts; no furrows, no ruts running in one direction, no grass carpet, no puddles. The texture is even over the whole
diamond and runs unchanged right up to its four straight edges: no rim, no border, no outline, no darker or lighter band
along the edges, no grass along the edges, no thickness and no side faces, because the tile will be laid side by side
with copies of itself. Nothing else in the picture. Pixel art: limited palette, every art pixel a sharp square block, no
smooth shading, no gradients, no anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF background.
```

Result of 64 (2026-12-11): **no picture.** Gemini answered: "I can't generate the image you requested right now due to
interests of third-party content providers. Please edit your prompt and try again."

### 64b. (a path, in other words; no picture)
```
The same picture again with another ground. Everything stays exactly as it is: the same wide 16:9 canvas, the same
diamond with its four corners in the same places, the same villager in the same place at the same size, the same pixel
art style with the same big art pixels, the same magenta background. The diamond is now BARE PACKED EARTH seen from
above, the surface of a village footpath: flat, hard, pale sandy-brown soil, clearly lighter and yellower than the dark
ploughed farmland, in three close light browns with a few slightly darker patches, scattered small pebbles and a few
tiny dry grass tufts; no furrows, no lines running in one direction, no green grass, no puddles. The texture is even
over the whole diamond and runs unchanged right up to its four straight edges: no rim, no border, no outline, no darker
or lighter band along the edges, no thickness and no side faces, because the tile will be laid side by side with copies
of itself. Nothing else in the picture. Pixel art: limited palette, every art pixel a sharp square block, no smooth
shading, no gradients, no anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF background.
```

Result of 64b (2026-12-11): **no picture**, the same answer.

### 65. (sand; no picture)
```
Draw the wide 16:9 picture with the dark blue water tile again and change only the ground. Everything else stays exactly
as it is: the same diamond with its four corners in the same places, the same villager in the same place at the same
size, the same pixel art style with the same big art pixels, the same magenta background. The diamond is now SAND seen
from above: flat pale yellow beach sand in three close warm sand colours, with soft low wind ripples drawn as short
slightly darker lines scattered evenly, a few tiny shells and small pebbles; no water, no grass, no footprints, no
rocks. The texture is even over the whole diamond and runs unchanged right up to its four straight edges: no rim, no
border, no outline, no darker or lighter band along the edges, no thickness and no side faces, because the tile will be
laid side by side with copies of itself. Nothing else in the picture. Pixel art: limited palette, every art pixel a
sharp square block, no smooth shading, no gradients, no anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF
background.
```

Result of 65 (2026-12-11): **no picture**, the same answer.

### 65b. (sand again five minutes later, in the wording that had worked for 55-63; no picture)
```
Good. The same picture again with another ground. Everything stays exactly as it is: the same wide 16:9 canvas, the same
diamond with its four corners in the same places, the same villager in the same place at the same size, the same pixel
art style with the same big art pixels, the same magenta background. The diamond is now SAND seen from above: flat pale
yellow sand in three close warm sand colours, with short slightly darker ripple lines scattered evenly over it and a few
small pebbles; no water, no grass, no footprints, no rocks. The texture is even over the whole diamond and runs
unchanged right up to its four straight edges: no rim, no border, no outline, no darker or lighter band along the edges,
no thickness and no side faces, because the tile will be laid side by side with copies of itself. Nothing else in the
picture. Pixel art: limited palette, every art pixel a sharp square block, no smooth shading, no gradients, no
anti-aliased edges, no blur. No text. Flat solid magenta #FF00FF background.
```

Result of 65b (2026-12-11): **no picture**, the same answer. Four requests in a row, for two subjects in four wordings,
the last after a pause: that points at the state of the chat or of the account, not at the subject. Nothing more was
sent.

**Where batch 12 stands.**
- In the repository (the owner's downloads, the same pixels saved as PNG): 52, 53, 54 (the wheat plot ripe, half grown
  and just come up), 55 (bare farmland), 56 (meadow grass), 59 (forest floor), 60 (rock), 61 (snow), 62 (shallow water)
  and 63 (deep water).
- Kept and still only in the chat: 57 (grass with wildflowers) and 58 (rough grass).
- Not drawn: a path, sand and mud. The chat stopped drawing after 63 (64-65b). To be asked again later in the same chat,
  which keeps the diamond and the villager, or in a new chat with the layout set up again (16:9, a 320 x 180 art px
  picture, the diamond 222 art px wide).
- The game's ground kinds with a picture at this scale are `ground_grass`, `ground_forest`, `ground_rock`, `ground_snow`,
  `ground_shallow`, `ground_deep` and `ground_farmland` (`GROUND` in `tools/art/iso_ground.py`), and its crop stages
  `crop_young`, `crop_tall` and `crop_ripe`. `grass_b`, `grass_c`, `path`, `sand` and `mud` have none there.

### 2b. `02b-trees-rocks.png` (16:9), replaces image 2
Image 2 drew every prop on a thick ground block, which cannot sit on the game's own ground tiles.
```
Isometric 2:1 pixel art prop sheet for a medieval fantasy village simulation, same style as the attached references.
Ten props in a 5x2 grid with wide magenta gaps. Each prop stands directly on the magenta background:
NO ground tile, NO base, NO grass patch, NO soil block, NO shadow under it; the trunk or stones simply end at the bottom.
Top row: round deciduous tree A, deciduous tree B, smaller deciduous tree C, pine tree A, pine tree B (trees tall and slim, about twice as tall as wide).
Bottom row: tree stump with a few wood chips, berry bush full of red berries, berry bush picked bare, cluster of grey boulders, clump of riverside reeds.
Crisp pixel art scaled up nearest-neighbor, flat magenta #FF00FF background, no text.
```
Attach: `0-overview-pair.png`, `4-close-river-bank.jpg`, `02-trees-rocks.png`.

