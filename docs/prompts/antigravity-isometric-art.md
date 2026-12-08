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
consistent pixel density inside one image. Scale: one map cell is about 6 m, a 128 x 64 px ground diamond; 1 m is about 21 px.

| Thing | Real size | In game (px tall unless noted) |
|---|---|---|
| ground cell | 6 m | 128 x 64 diamond |
| person (human, demon, guard) | 1.7 m | 36 |
| sheep | 0.9 m at the back, 1.3 m long | 20 tall, 28 long |
| deer | 1.1 m at the shoulder, 1.8 m head up | 38 |
| wolf | 0.8 m at the shoulder, 1.5 m long | 17 tall, 32 long |
| rabbit | 0.3 m | 7 (drawn a little large to stay readable) |
| dragon | 6.5 m tall standing, 16 m nose to tail, 20 m wingspan | 140 tall, 340 long |
| cottage | 6 m wide, 6.5 m to the ridge | 128 wide, 140 |
| storehouse (2 x 2 cells) | 12 m wide, 8 m | 256 wide, 170 |
| deciduous tree | 10 m | 210 |
| pine | 12 m | 250 |
| berry bush, boulders, well, market stall | 1 m, 1 m, 2.5 m, 2.5 m | 21, 21, 52, 52 |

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

