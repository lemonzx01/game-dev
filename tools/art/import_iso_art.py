"""Imports Antigravity's isometric art (Assets/Source/iso-art-2026-12-08/*.png) into one game atlas at real proportions.

Pipeline (deterministic, Pillow + NumPy only):
1. every source image is 240 x 134 art pixels upscaled to 1376 x 768: sample the centre of each art pixel (median)
2. key out the magenta background (and the darker magenta grid lines some sheets have)
3. cut each sheet by its known layout (rows x columns), trimming each cell to its opaque box
4. rescale every sprite to its real size (docs/prompts/antigravity-isometric-art.md): one map cell is a 64 x 32 diamond
   (about 6 m, so 1 m is about 10.7 px). Ground and buildings are scaled by footprint width, creatures and trees by height.
5. ground tiles keep only the top face, inset past the dark rim, cut to an exact diamond so tiles join without seams
Output: Game/Assets/Art/iso/iso_atlas.png and iso_atlas.json (name -> region, anchor). Anchor = the sprite pixel placed on
the world point: a creature's feet, a building's front footprint corner, a tile's centre.
Run: python tools/art/import_iso_art.py [preview.png]
"""
import json
import sys
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'Assets/Source/iso-art-2026-12-08'
OUT = ROOT / 'Game/Assets/Art/iso'
NATIVE = (240, 134)
TILE_W, TILE_H = 64, 32
M = TILE_W / 6.0  # px per metre

GROUND = ['grass_a', 'grass_b', 'grass_c', 'forest', 'rock', 'snow', 'shallow', 'deep', 'farmland', 'path', 'sand', 'mud']
# 02b-trees-rocks.png (2 x 5): name, target height px. Trees stay at 1x (None): their native 59-78 px are 5.5-7.3 m, a real
# size, and enlarging by a non-whole factor makes chunky, uneven pixels. Small props shrink to real height.
PROPS = [
    ('tree_a', None), ('tree_b', None), ('tree_c', None), ('pine_a', None), ('pine_b', None),
    ('stump', round(0.65 * M)), ('berry_full', round(1.3 * M)), ('berry_bare', round(1.2 * M)),
    ('boulders', round(2.0 * M)), ('reeds', round(1.8 * M)),
]
# Pixel grid per source image: the 1376 x 768 sheets are 240 x 134 art px; the 1024 x 571 redo images are 4 image px per
# art px (256 x 143).
GRIDS = {'02b-trees-rocks': (256, 143), '12-dragon': (256, 143)}
HOUSES = ['house_thatch', 'house_slate', 'house_tile', 'site_1', 'site_2', 'site_3']
PEOPLE = ['idle', 'walk_0', 'walk_1', 'walk_2', 'walk_3', 'work', 'attack']
PERSON_H = round(1.7 * M)
DRAGON_H = None  # 1x: its native 59-61 px standing is about 5.5 m; a non-whole enlargement would make chunky pixels


def straight(back_row=1, back_mirror=False):
    return {'front': [(0, c, False) for c in range(7)], 'back': [(back_row, c, back_mirror) for c in range(7)]}


# Every sheet is normalised to two facings: 'front' looks down-right (+x), 'back' looks up-right (-y); the renderer
# mirrors them for the other two directions. Picks are (row, column, mirror) per output column, because the generated
# sheets do not all follow the prompt's layout (the sheep sheet has 4 rows with mixed facings, the wolf 3 rows).
# Heights are real size in px, measured on the tallest idle/walk frame (head up, so a little over shoulder height).
CREATURES = {  # name: (file, rows x cols, height px, column names, picks)
    'human': ('05-villager', (2, 7), PERSON_H, PEOPLE, straight()),
    'guard': ('06-guard', (2, 7), PERSON_H, PEOPLE, straight()),
    'demon': ('07-demon', (2, 7), PERSON_H, PEOPLE, straight()),
    'sheep': ('08-sheep', (4, 7), round(1.0 * M), PEOPLE[:5] + ['graze', 'rest'], {
        'front': [(1, 0, False), (1, 2, False), (1, 3, False), (1, 4, False), (1, 1, True), (1, 5, True), (1, 6, False)],
        'back': [(2, c, True) for c in range(6)] + [(2, 6, False)]}),
    'deer': ('09-deer', (2, 7), round(1.8 * M), PEOPLE[:5] + ['graze', 'alert'], straight(back_mirror=True)),
    'rabbit': ('10-rabbit', (2, 7), 6, PEOPLE[:5] + ['graze', 'alert'], straight()),  # 0.3 m is 3 px: drawn larger
    'wolf': ('11-wolf', (3, 7), round(0.95 * M), PEOPLE[:5] + ['eat', 'attack'], {
        'front': [(0, c, False) for c in range(7)],
        'back': [(1, c, True) for c in range(5)] + [(1, 5, False), (1, 6, False)]}),
    # 12-dragon.png is 2 x 3 (idle, walk, attack). Bottom middle turned front-right in the source, so back_walk reuses (1, 0).
    'dragon': ('12-dragon', (2, 3), DRAGON_H, ['idle', 'walk', 'attack'], {
        'front': [(0, 0, False), (0, 1, False), (0, 2, False)],
        'back': [(1, 0, False), (1, 0, False), (1, 2, False)]}),
}
# Buildings are drawn wider than their one cell so they read as homes beside 18 px people, trees and fields (the owner
# found 64 px houses too small): a cottage about 7.5 m wide, the storehouse about 9 m. They slightly overhang the
# neighbouring cells.
HOUSE_W, STORE_W = 80, 96
CROP_LOWER = 5  # tall and ripe crop: stalks lowered from about 1.1 m to 0.65 m so fields never bury the houses
TOWN = [  # name, centre on the 240 x 134 sheet, width px, height px (one of them; the other follows), kind
    # really 2 x 2 cells, but the simulation puts farm plots on the cells next to the town centre
    ('storehouse', (60, 36), STORE_W, None, 'building'),
    ('well', (207, 28), None, round(3.0 * M), 'prop'),  # 3 m to the roof ridge
    ('stall', (148, 70), None, round(2.8 * M), 'prop'),
    ('dock', (209, 76), TILE_W, None, 'building'),
    ('crop_young', (30, 117), TILE_W, None, 'building'),
    ('crop_tall', (90, 113), TILE_W, None, 'building'),
    ('crop_ripe', (150, 112), TILE_W, None, 'building'),
    ('fence', (210, 115), TILE_W // 2, None, 'prop'),  # runs along one tile edge
]
OUTLINED = {'sheep', 'deer', 'rabbit', 'wolf'}  # small animals get a 1 px rim back after shrinking (counted in height)


def native(path):
    im = np.asarray(Image.open(path).convert('RGB')).astype(int)
    h, w = im.shape[:2]
    gw, gh = GRIDS.get(Path(path).stem, NATIVE)
    px, py = w / gw, h / gh
    out = np.zeros((gh, gw, 3), np.uint8)
    for j in range(gh):
        y0, y1 = int((j + .25) * py), max(int((j + .75) * py), int((j + .25) * py) + 1)
        for i in range(gw):
            x0, x1 = int((i + .25) * px), max(int((i + .75) * px), int((i + .25) * px) + 1)
            out[j, i] = np.median(im[y0:y1, x0:x1].reshape(-1, 3), axis=0)
    return out


def background(rgb):
    r, g, b = rgb[..., 0].astype(int), rgb[..., 1].astype(int), rgb[..., 2].astype(int)
    return (r - g > 70) & (b - g > 70) & (np.abs(r - b) < 80)


def rgba(rgb):
    """Keys out the magenta background, then repairs pixels where magenta blended into the art: the outer rim and the
    gaps between thin strokes (wheat stalks, legs), which downsampling mixes. Such a pixel is obs = t*magenta +
    (1-t)*C; C is taken as its least-magenta opaque neighbour within 2 px. Tinted pixels get C, mostly-magenta ones
    become transparent."""
    a = np.dstack([rgb, np.where(background(rgb), 0, 255).astype(np.uint8)])
    solid = a[..., 3] > 0
    f = a[..., :3].astype(float)
    h, w = solid.shape
    mag = np.where(solid, (f[..., 0] + f[..., 2]) / 2 - f[..., 1], np.inf)  # magenta-likeness
    best, ref = mag.copy(), f.copy()
    pm, pf = np.pad(mag, 2, constant_values=np.inf), np.pad(f, ((2, 2), (2, 2), (0, 0)))
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            m2, f2 = pm[2 + dy:2 + dy + h, 2 + dx:2 + dx + w], pf[2 + dy:2 + dy + h, 2 + dx:2 + dx + w]
            better = m2 < best
            best[better], ref[better] = m2[better], f2[better]
    mg = np.array([255.0, 0, 255.0])
    d = mg - ref
    t = np.clip(((f - ref) * d).sum(-1) / np.maximum((d * d).sum(-1), 1), 0, 1)
    off = np.linalg.norm(f - (ref + t[..., None] * d), axis=-1)  # a real blend lies on the ref-to-magenta line
    t = np.where(solid & (off < 80), t, 0)
    a[t > 0.15, :3] = ref[t > 0.15].astype(np.uint8)
    a[t > 0.65, 3] = 0
    # a dark outline blended with magenta reads purple and matches no lighter neighbour; there the excess of red and
    # blue over green is itself the magenta share (no art colour here has both red and blue above green)
    f = a[..., :3].astype(float)
    t2 = np.clip((np.minimum(f[..., 0], f[..., 2]) - f[..., 1]) / 255.0, 0, 0.9)
    t2 = np.where((a[..., 3] > 0) & (t2 > 0.06), t2, 0)
    a[..., :3] = np.clip((f - t2[..., None] * mg) / (1 - t2)[..., None], 0, 255).astype(np.uint8)
    return a


def trim(a):
    ys, xs = np.nonzero(a[..., 3])
    if len(ys) == 0: raise ValueError('empty cell')
    return a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def blobs(mask):
    """8-connected components of a boolean mask, as lists of (y, x)."""
    h, w = mask.shape
    seen = np.zeros_like(mask)
    out = []
    for y in range(h):
        for x in range(w):
            if not mask[y, x] or seen[y, x]: continue
            q, pts = deque([(y, x)]), []
            seen[y, x] = True
            while q:
                cy, cx = q.popleft()
                pts.append((cy, cx))
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        ny, nx = cy + dy, cx + dx
                        if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and not seen[ny, nx]:
                            seen[ny, nx] = True
                            q.append((ny, nx))
            out.append(pts)
    return out


def subjects(a, min_px=6, big=0.3):
    """The drawn things on a sheet: each is one blob of at least `big` x the median blob size, plus small detached bits
    (a spear tip, an ear) inside its box. Returns [x0, y0, x1, y1, pixels] per subject."""
    bl = [b for b in blobs(a[..., 3] > 0) if len(b) >= min_px]
    big_px = sorted(len(b) for b in bl)[len(bl) // 2] * big
    boxes = []
    for b in sorted(bl, key=len, reverse=True):
        ys, xs = [p[0] for p in b], [p[1] for p in b]
        if len(b) >= big_px:
            boxes.append([min(xs), min(ys), max(xs), max(ys), list(b)])
            continue
        cy, cx = sum(ys) / len(ys), sum(xs) / len(xs)
        home = [bx for bx in boxes if bx[0] - 3 <= cx <= bx[2] + 3 and bx[1] - 3 <= cy <= bx[3] + 3]
        if home:  # rows can overlap (wolf sheet): give the bit to the subject whose middle is nearest
            min(home, key=lambda bx: abs((bx[0] + bx[2]) / 2 - cx) + abs((bx[1] + bx[3]) / 2 - cy))[4].extend(b)
    return boxes


def cut(a, pts):
    keep = np.zeros(a.shape[:2], bool)
    for y, x in pts: keep[y, x] = True
    sub = a.copy()
    sub[~keep, 3] = 0
    return trim(sub)


def frames(a, rows, cols):
    """Cuts a sheet into frames[row][col]: subjects grouped into rows by their centre height (rows may overlap: the
    wolf sheet's do), then sorted left to right. Fails loudly when the sheet does not match rows x cols."""
    boxes = subjects(a)
    heights = sorted(bx[3] - bx[1] for bx in boxes)
    gap = heights[len(heights) // 2] * 0.5
    grouped = []
    for bx in sorted(boxes, key=lambda bx: (bx[1] + bx[3]) / 2):
        c = (bx[1] + bx[3]) / 2
        if grouped and c - grouped[-1][0] < gap: grouped[-1][1].append(bx)
        else: grouped.append([c, [bx]])
        grouped[-1][0] = c  # split rows where consecutive centres jump, not by distance from the row's first frame
    got = [len(g[1]) for g in grouped]
    if got != [cols] * rows: raise ValueError(f'sheet has rows of {got}, expected {rows} x {cols}')
    return [[cut(a, bx[4]) for bx in sorted(row, key=lambda bx: bx[0])] for _, row in grouped]


def cells(a, rows, cols):
    return [f for row in frames(a, rows, cols) for f in row]


def scale(a, w=None, h=None, cut=128):
    """Box-filter resize (premultiplied, so transparent pixels do not bleed into the edges), then hard alpha at `cut`:
    lower keeps thin legs and tails when a sprite shrinks a lot."""
    sh, sw = a.shape[:2]
    if w is None: w = max(1, round(sw * h / sh))
    if h is None: h = max(1, round(sh * w / sw))
    if w > sw and h > sh:  # enlarging: nearest keeps hard pixel edges (a box filter would blend them)
        return np.asarray(Image.fromarray(a, 'RGBA').resize((w, h), Image.Resampling.NEAREST)).copy()
    pre = a.astype(float)
    pre[..., :3] *= pre[..., 3:4] / 255
    big = Image.fromarray(np.clip(pre, 0, 255).astype(np.uint8), 'RGBA').resize((w, h), Image.Resampling.BOX)
    o = np.asarray(big).astype(float)
    alpha = o[..., 3:4]
    o[..., :3] = np.where(alpha > 0, o[..., :3] * 255 / np.maximum(alpha, 1), 0)
    o[..., 3] = np.where(o[..., 3] >= cut, 255, 0)
    return np.clip(o, 0, 255).astype(np.uint8)


def lower(a, k):
    """Makes a raised block (a crop field) k px lower without moving its footprint: in each column the k rows just above
    its bottom edge pixel are removed and everything above drops by k."""
    out = np.zeros_like(a)
    for x in range(a.shape[1]):
        ys = np.nonzero(a[:, x, 3])[0]
        if len(ys) == 0: continue
        yb = ys[-1]
        keep = a[:max(0, yb - k), x]
        out[k:k + len(keep), x] = keep
        out[yb, x] = a[yb, x]
    return out[k:]


def outline(a):
    """Adds a 1 px dark rim (a darkened copy of the neighbouring colour) around a small sprite, as the source art has
    before shrinking; keeps tiny animals readable. Grows the sprite by 1 px on each side."""
    a = np.pad(a, ((1, 1), (1, 1), (0, 0)))
    solid = a[..., 3] > 0
    out = a.copy()
    for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        src = np.roll(np.roll(solid, dy, 0), dx, 1)
        col = np.roll(np.roll(a, dy, 0), dx, 1)
        take = ~solid & src & (out[..., 3] == 0)
        out[take, :3] = (col[take, :3] * 0.3).astype(np.uint8)
        out[take, 3] = 255
    return out


def diamond_mask(w, h):
    yy, xx = np.mgrid[0:h, 0:w]
    return (np.abs(xx + 0.5 - w / 2) / (w / 2) + np.abs(yy + 0.5 - h / 2) / (h / 2)) <= 1.0


def fill(a):
    """Gives every transparent pixel the colour of its nearest opaque neighbour (grown ring by ring), fully opaque."""
    a = a.copy()
    r, g, b = a[..., 0].astype(int), a[..., 1].astype(int), a[..., 2].astype(int)
    a[(r - g > 25) & (b - g > 25), 3] = 0  # magenta blended into the edge
    solid = a[..., 3] > 0
    while not solid.all():
        grown = solid.copy()
        for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            src = np.roll(np.roll(solid, dy, 0), dx, 1)
            col = np.roll(np.roll(a, dy, 0), dx, 1)
            take = ~grown & src
            a[take] = col[take]
            grown |= take
        if (grown == solid).all(): break
        solid = grown
    a[..., 3] = 255
    return a


def fill_holes(a):
    """Closes transparent pixels enclosed by the sprite (keyed-out magenta inside a crown) with the colour of their
    darkest opaque neighbour; transparency reachable from the border stays."""
    a = a.copy()
    clear = a[..., 3] == 0
    outside = np.zeros_like(clear)
    outside[0, :], outside[-1, :], outside[:, 0], outside[:, -1] = clear[0, :], clear[-1, :], clear[:, 0], clear[:, -1]
    while True:
        grown = outside.copy()
        grown[1:] |= outside[:-1]; grown[:-1] |= outside[1:]; grown[:, 1:] |= outside[:, :-1]; grown[:, :-1] |= outside[:, 1:]
        grown &= clear
        if (grown == outside).all(): break
        outside = grown
    holes = clear & ~outside
    while holes.any():
        for y, x in zip(*np.nonzero(holes)):
            near = [a[y + dy, x + dx] for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1))
                    if 0 <= y + dy < a.shape[0] and 0 <= x + dx < a.shape[1] and a[y + dy, x + dx, 3] > 0]
            if near:
                a[y, x] = min(near, key=lambda c: int(c[0]) + int(c[1]) + int(c[2]))
                a[y, x, 3] = 255
        holes = (a[..., 3] == 0) & ~outside
    return a


def ground_tile(a, inset=6):
    """Top face of an isometric block, past its rim, stretched onto an exact TILE_W x TILE_H diamond."""
    w = a.shape[1]
    face = a[:w // 2]
    fh, fw = face.shape[:2]
    face = fill(face[inset // 2:fh - inset // 2, inset:fw - inset])
    t = scale(face, TILE_W, TILE_H)
    t[~diamond_mask(TILE_W, TILE_H), 3] = 0
    return t


def build():
    sprites = {}  # name -> (rgba, (anchor x, anchor y), kind)

    for name, cell in zip(GROUND, cells(rgba(native(SRC / '01-terrain.png')), 3, 4)):
        sprites[name] = (ground_tile(cell), (TILE_W // 2, TILE_H // 2), 'ground')

    for (name, height), cell in zip(PROPS, cells(rgba(native(SRC / '02b-trees-rocks.png')), 2, 5)):
        s = fill_holes(cell if height is None else scale(cell, h=height))
        base_xs = np.nonzero(s[-min(3, s.shape[0]):, :, 3])[1]
        ax = int(round(base_xs.mean())) if len(base_xs) else s.shape[1] // 2
        sprites[name] = (s, (ax, s.shape[0] - 1), 'prop')

    for name, cell in zip(HOUSES, cells(rgba(native(SRC / '03-houses.png')), 2, 3)):
        s = scale(cell, w=HOUSE_W)
        sprites[name] = (s, (HOUSE_W // 2, s.shape[0] - 1), 'building')

    for sp, (file, (rows, cols), height, names, picks) in CREATURES.items():
        fr = frames(rgba(native(SRC / f'{file}.png')), rows, cols)
        rim = 2 if sp in OUTLINED else 0
        walk_count = sum(1 for col in names if col == 'idle' or col.startswith('walk'))
        tallest = max(fr[r][c].shape[0] for r, c, _ in picks['front'][:walk_count])  # idle/walk set the scale (others lean)
        for facing, pick in picks.items():
            for col, (r, c, mirror) in zip(names, pick):
                f = fr[r][c][:, ::-1] if mirror else fr[r][c]
                s = f.copy() if height is None else scale(f, h=max(1, round(f.shape[0] * (height - rim) / tallest)), cut=128 if not rim else 80)
                if rim: s = outline(s)
                sprites[f'{sp}_{facing}_{col}'] = (s, (s.shape[1] // 2, s.shape[0] - 1), 'creature')

    # town landmarks: the sheet has no grid, so each is found by where it was drawn (native px centre). Things that
    # cover whole tiles scale to their footprint width; small props to their real height.
    a = rgba(native(SRC / '04-town.png'))
    boxes = subjects(a, big=0.1)  # the fence is far smaller than the barn
    for name, (cx, cy), w, h, kind in TOWN:
        bx = min(boxes, key=lambda b: abs((b[0] + b[2]) / 2 - cx) + abs((b[1] + b[3]) / 2 - cy))
        if abs((bx[0] + bx[2]) / 2 - cx) + abs((bx[1] + bx[3]) / 2 - cy) > 20: raise ValueError(f'{name} not found')
        s = scale(cut(a, bx[4]), w=w, h=h)
        if name in ('crop_tall', 'crop_ripe'): s = lower(s, CROP_LOWER)
        sprites[name] = (s, (s.shape[1] // 2, s.shape[0] - 1), kind)
    return sprites


def pack(sprites, width=512):
    x = y = row = 0
    places = {}
    for name, (s, _, _) in sorted(sprites.items(), key=lambda kv: -kv[1][0].shape[0]):
        h, w = s.shape[:2]
        if x + w > width: x, y, row = 0, y + row + 1, 0
        places[name] = (x, y)
        x += w + 1
        row = max(row, h)
    atlas = np.zeros((y + row + 1, width, 4), np.uint8)
    meta = {}
    for name, (s, (ax, ay), kind) in sprites.items():
        px, py = places[name]
        h, w = s.shape[:2]
        atlas[py:py + h, px:px + w] = s
        meta[name] = {'x': px, 'y': py, 'w': w, 'h': h, 'ax': ax, 'ay': ay, 'kind': kind}
    return atlas, meta


def preview(sprites, path, zoom=4):
    """Real-size check: a grass patch with a house, people and animals standing on it, enlarged for viewing."""
    cols = rows = 8
    W, H = (cols + rows) * TILE_W // 2 + 40, (cols + rows) * TILE_H // 2 + 120
    canvas = Image.new('RGBA', (W, H), (40, 44, 52, 255))
    ox, oy = rows * TILE_W // 2 + 20, 100

    def at(cx, cy):  # world position of a cell-space point
        return ox + (cx - cy) * TILE_W / 2, oy + (cx + cy) * TILE_H / 2

    def put(name, cx, cy):
        s, (ax, ay), _ = sprites[name]
        x, y = at(cx, cy)
        im = Image.fromarray(s, 'RGBA')
        canvas.alpha_composite(im, (int(round(x - ax)), int(round(y - ay))))

    for cy in range(rows):
        for cx in range(cols):
            g = 'farmland' if cy == 7 and cx < 3 else 'path' if cx == 4 and cy < 7 else \
                ['grass_a', 'grass_b'][(cx * 5 + cy * 3) % 2]  # grass_c's dark blotches read as shadows: kept for later
            put(g, cx + .5, cy + .5)
    # buildings at the bottom vertex of their footprint, props and creatures at their feet
    objs = [('tree_a', 0.5, 1.5), ('pine_a', 1.5, 0.5), ('house_thatch', 2, 2), ('house_slate', 4, 1), ('house_tile', 7, 1), ('storehouse', 8, 7),
            ('crop_young', 1, 8), ('crop_tall', 2, 8), ('crop_ripe', 3, 8), ('well', 2.6, 4.6), ('stall', 6.6, 3.6),
            ('stump', 5.4, 2.2), ('berry_full', 6.2, 2.4), ('boulders', 7.4, 3.0), ('fence', 3.2, 7.0),
            ('human_front_idle', 3.4, 3.4), ('guard_front_walk_1', 4.5, 4.2),
            ('demon_back_walk_1', 1.4, 5.0), ('sheep_front_idle', 5.5, 6.0), ('sheep_back_graze', 6.0, 7.4),
            ('deer_front_idle', 7.4, 4.8), ('wolf_front_walk_1', 3.0, 6.0), ('rabbit_front_idle', 1.2, 6.4),
            ('dragon_front_idle', 5.2, 5.2)]
    for name, cx, cy in sorted(objs, key=lambda o: o[1] + o[2]):
        put(name, cx, cy)
    # every creature at real size along the top, in the four directions the renderer draws: down-right (front),
    # down-left (front mirrored), up-right (back), up-left (back mirrored)
    x = 6
    for sp in CREATURES:
        if sp == 'dragon': continue
        for name, flip in ((f'{sp}_front_walk_1', False), (f'{sp}_front_walk_1', True), (f'{sp}_back_walk_1', False),
                           (f'{sp}_back_walk_1', True)):
            s = sprites[name][0][:, ::-1] if flip else sprites[name][0]
            canvas.alpha_composite(Image.fromarray(np.ascontiguousarray(s), 'RGBA'), (x, 60 - s.shape[0]))
            x += s.shape[1] + 3
        x += 8
    canvas = canvas.resize((W * zoom, H * zoom), Image.Resampling.NEAREST)
    canvas.save(path)


if __name__ == '__main__':
    sprites = build()
    OUT.mkdir(parents=True, exist_ok=True)
    atlas, meta = pack(sprites)
    Image.fromarray(atlas, 'RGBA').save(OUT / 'iso_atlas.png')
    (OUT / 'iso_atlas.json').write_text(json.dumps({'tile': [TILE_W, TILE_H], 'sprites': meta}, indent=1), encoding='utf-8')
    # the ground tiles again as one grid-aligned strip, for the isometric TileSet (atlas column i = GROUND[i])
    strip = np.zeros((TILE_H, TILE_W * len(GROUND), 4), np.uint8)
    for i, name in enumerate(GROUND): strip[:, i * TILE_W:(i + 1) * TILE_W] = sprites[name][0]
    Image.fromarray(strip, 'RGBA').save(OUT / 'iso_ground.png')
    print(f'{len(meta)} sprites, atlas {atlas.shape[1]}x{atlas.shape[0]}')
    if len(sys.argv) > 1: preview(sprites, sys.argv[1])
