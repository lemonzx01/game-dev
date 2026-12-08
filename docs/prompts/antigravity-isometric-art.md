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
- a long muscular tail ending in a bladed spade;
- deep red scales with golden horns and spine tips (the owner's red references and the red sheet agree).

The owner kept only two sheets as the reference ("แค่นี้พอ"): the red one with its wings spread and the bronze one that
walks on its wings. A third, dark blue sketch was dropped: do not use it.

The owner then said a dragon or a wyvern is fine ("มังกรหรือไวเวิร์นก็ได้"): the style matters more than the leg count.
Last, the owner settled it: a dragon built like the ones in their favourite fantasy series, two hind legs and wings as
its forelimbs (no separate front legs, as no real vertebrate has six limbs), and it does breathe fire. So the prompt
asks for a fire-breathing dragon with wyvern anatomy, and the game keeps calling it a dragon.

At game size the dragon is about 60 px tall, so the pixel art can only keep the silhouette and the main colours: the
wing-walking pose, the spiked head, the spade tail, the red and gold. Paste this message into Antigravity:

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
An original fire-breathing RED DRAGON with two legs, drawn like a real wild animal from a natural-history study, an apex predator, not a cartoon:
lean, muscular and heavily armoured with overlapping deep red scales, darker crimson in the shadows, golden highlights on
the horns and spine tips, paler cream-red plated belly scales.
A long angular head like a crocodile crossed with a bird of prey: a crown of swept-back golden horns, brow spikes, a
row of jaw spikes and many sharp teeth; amber eyes. A long powerful neck. A ridge of golden-tipped spines from the
head down the back to the tail. A long muscular tail ending in a bladed spade.
Believable anatomy with four limbs only, NOT a four-legged dragon: two thick hind legs with big talons, and the wings
ARE its forelimbs:
huge leathery wings with dark red membranes, visible veins, long bony fingers, a ragged trailing edge and a hooked claw
at each wrist. On the ground it walks on its hind legs and the knuckles of its folded wings, like a bat, head low and
forward like a stalking predator.
TRUE isometric three-quarter views like the attached wolf, not a side view:
top row facing DOWN-RIGHT toward the viewer (we see the chest, the face and the right flank, the tail goes up-left
behind it); bottom row facing UP-RIGHT away from the viewer (we see the back, the spine ridge, the folded wings from
behind and the back of the head, the tail comes toward the lower left).
Each row, left to right, 6 frames: standing, walk 1, walk 2, walk 3, walk 4, breathing fire forward.
The 4 walk frames must clearly differ: a heavy four-point stalk where hind legs and wing wrists move in turn, the body
stays level.
When breathing fire it rears up on its hind legs with the wings spread wide and high, and the fire is a bright
yellow-orange jet from the jaws.
About 64 pixels tall standing in native pixels, feet on the same baseline in every frame.
Leave at least 12 pixels of magenta between frames so wings and tails never touch.
Crisp pixel art scaled up 4x nearest-neighbor, flat solid magenta #FF00FF background, no text, no ground, no shadow.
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
