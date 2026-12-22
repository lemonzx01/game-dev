"""Ground textures and crop plots at true size (sheets 52-63): one atlas texel is one art pixel of the drawing.

Every sheet is 2720 x 1530 and drawn on an 8.5 px grid (320 x 180 art px), so nothing is resampled. The drawn diamond is
222 x 115 art px, the map cell 204 x 102. The spare margin is used to join pieces of the drawing along a minimum-error
cut (image quilting): every output texel is an original art pixel, none is blended or recoloured.

ground_*  204 x 102 rectangles that repeat in x and y. They hold the cell pattern twice, offset by (102, 51), because the
          cell lattice has the periods (102, 51) (cell +x, down-right) and (-102, 51) (cell +y, down-left).
crop_*    one plot: the 204 x 102 cell diamond with the plants standing above it, anchored at its front corner.
build(src) returns name -> (rgba, (anchor x, anchor y), kind), as import_iso_art.build does.
"""
import numpy as np

import iso_common as iso

GRID = (320, 180)
CELL_W, CELL_H = 204, 102
AX, AY = CELL_W // 2, CELL_H // 2      # cell +x is (AX, AY) texels, cell +y is (-AX, AY)
# (row, column) of the cell's back corner on the sheet. The first is the cell in the middle of the drawn diamond; at the
# second no sprout of the young crop crosses the cell border, and the bare farmland shares it so that furrows line up.
CORNER, FIELD_CORNER = (53, 160), (63, 150)
# name: (sheet, art px left out at both ends of its upper and of its lower rows (the drawn diamond's rim), back corner)
GROUND = {
    'ground_grass': ('56-ground-grass-a-204-cell', 2, 2, CORNER),
    'ground_forest': ('59-ground-forest-204-cell', 3, 3, CORNER),
    'ground_rock': ('60-ground-rock-204-cell', 3, 3, CORNER),
    'ground_snow': ('61-ground-snow-204-cell', 2, 2, CORNER),
    'ground_shallow': ('62-ground-shallow-204-cell', 3, 3, CORNER),
    'ground_deep': ('63-ground-deep-204-cell', 3, 3, CORNER),
    'ground_farmland': ('55-ground-farmland-204-cell', 2, 9, FIELD_CORNER),
}


def sheet(src, stem):
    """The sheet on its own art-pixel grid, as drawn, and the mask of its plot. The plot is the largest blob; the
    reference villager is a separate one and is dropped here."""
    rgb = iso.native(src / f'{stem}.png', GRID)
    ys, xs = np.array(max(iso.blobs(iso.rgba(rgb)[..., 3] > 0), key=len)).T
    solid = np.zeros(rgb.shape[:2], bool)
    solid[ys, xs] = True
    return rgb, solid


def shear(a, k, width, x0=0, fill=-1):
    """Moves every row y by k * y whole pixels: out[y, x] = a[y, x - k * y + x0]."""
    out = np.full((a.shape[0], width) + a.shape[2:], fill, a.dtype)
    for y in range(a.shape[0]):
        x = np.arange(width) - k * y + x0
        good = (x >= 0) & (x < a.shape[1])
        out[y, good] = a[y, x[good]]
    return out


def best_cut(left, right, ok_left, ok_right, skew, closed=False, reach=8):
    """Joins two pictures of the same place, `left` and `right` (H x W x channels), along the cheapest line that crosses
    every row once. Returns cut[y]: columns < cut[y] come from left, the others from right. The price is the colour
    difference of the two pictures along every pixel border the line follows; a pixel only one picture has must come from
    that one. The pictures are sheared: the pixel really below (y, x) is (y + 1, x + skew). With closed=True the last row
    is followed by the first one, so the line repeats down the plane."""
    shared = np.nonzero((ok_left & ok_right).any(0))[0]
    x0, x1 = max(shared[0] - 1, 0), shared[-1] + 2      # the line stays where the pictures overlap
    left, right, ok_left, ok_right = left[:, x0:x1], right[:, x0:x1], ok_left[:, x0:x1], ok_right[:, x0:x1]
    h, w = ok_left.shape
    both = ok_left & ok_right
    diff = np.where(both, np.sqrt(((left.astype(float) - right.astype(float)) ** 2).sum(-1)), 0)
    zero = np.zeros((h, 1))
    row = np.zeros((h, w + 1))
    row[:, 1:w] = diff[:, :-1] + diff[:, 1:]                                     # the border between columns c - 1 and c
    row += 1e4 * np.concatenate([zero, np.cumsum(~ok_left & ok_right, 1)], 1)     # right-only pixels left of the line
    row += 1e4 * np.concatenate([np.cumsum((~ok_right & ok_left)[:, ::-1], 1)[:, ::-1], zero], 1)
    cols = np.arange(w + 1)
    near = np.abs(cols[None, :] - cols[:, None]) <= reach

    def step(y):
        """Price of going from column c (first index) in row y to column c2 in the next row."""
        below = np.zeros(w)
        x = cols[:-1][(cols[:-1] + skew >= 0) & (cols[:-1] + skew < w)]
        below[x] = diff[(y + 1) % h, x + skew]
        run = np.concatenate([[0.0], np.cumsum(diff[y] + below)])
        return np.where(near, np.abs(run[np.clip(cols - skew, 0, w)][None, :] - run[:, None]), np.inf)

    steps = [step(y) for y in range(h if closed else h - 1)]

    def solve(first):
        cost, back = first, []
        for y in range(1, h):
            t = cost[:, None] + steps[y - 1]
            back.append(np.argmin(t, 0))
            cost = t[back[-1], cols] + row[y]
        return cost, back

    def trace(end, back):
        cut = [int(end)]
        for b in reversed(back): cut.append(int(b[cut[-1]]))
        return np.array(cut[::-1]) + x0

    if not closed:
        cost, back = solve(row[0])
        return trace(np.argmin(cost), back)
    best, line = np.inf, None
    for start in np.nonzero(row[0] < 1e4)[0]:
        first = np.full(w + 1, np.inf)
        first[start] = row[0, start]
        cost, back = solve(first)
        cost = cost + steps[-1][:, start]
        if cost.min() < best: best, line = cost.min(), trace(np.argmin(cost), back)
    return line


# ---------------------------------------------------------------- textures that repeat over the cell lattice

def inset(solid, upper, lower):
    """Drops the rim of the drawn diamond: `upper` art px at both ends of the rows of its upper half, `lower` below."""
    out = np.zeros_like(solid)
    ys = np.nonzero(solid.any(1))[0]
    for y in ys:
        xs = np.nonzero(solid[y])[0]
        px = upper if y <= (ys[0] + ys[-1]) / 2 else lower
        if len(xs) > 2 * px: out[y, xs[0] + px:xs[-1] + 1 - px] = True
    return out


def lattice_tile(rgb, ok, corner):
    """Quilts one drawn diamond (ok = its usable pixels) into a texture that repeats with (AX, AY) and (-AX, AY).
    Returns the source pixel (row, column) of every texel of a CELL_H x CELL_W rectangle; texel (0, 0) lies at the back
    corner of a cell, which is the pixel `corner` of the drawing.
    Both joins are done in a frame where the join is upright, reached by moving whole rows."""
    ys = np.nonzero(ok.any(1))[0]
    ok, top = ok[ys[0]:ys[-1] + 1], ys[0]
    h, w = ok.shape
    where = np.full((h, w, 2), -1)
    yy, xx = np.nonzero(ok)
    where[yy, xx] = np.stack([yy + top, xx], 1)

    def colour(a): return rgb[a[..., 0], a[..., 1]], a[..., 0] >= 0

    # 1. Join the drawing with its copy one cell down-right; the join runs down-left. In the frame x + 2 y it is upright
    #    and that copy lies CELL_W columns to the right and AY rows down. Only the rows both copies have need a cut.
    wide = w + 2 * h
    first = shear(where, 2, wide + CELL_W)
    second = np.full_like(first, -1)
    second[AY:, CELL_W:] = first[:-AY, :-CELL_W]
    (ca, oa), (cb, ob) = colour(first), colour(second)
    rows = np.nonzero((oa & ob).any(1))[0]
    y0, y1 = rows[0], rows[-1] + 1
    cut = best_cut(ca[y0:y1], cb[y0:y1], oa[y0:y1], ob[y0:y1], 2)
    #    The joined copies form an endless band. In the frame x - 2 y it is upright and repeats every AY rows.
    off = 2 * h
    band = np.full((AY, w + off, 2), -1)
    for y in range(h):
        use = first[y, :, 0] >= 0
        cols = np.arange(use.size)
        if y0 <= y < y1: use &= cols < cut[y - y0]                      # right of the cut lies copy 1
        if y0 <= y + AY < y1: use &= cols + CELL_W >= cut[y + AY - y0]  # left of the cut lies copy -1
        x = cols[use] - 4 * y + off
        band[y % AY, x] = first[y, use]
    # 2. Join the band with its copy one cell down-left: in this frame that copy lies CELL_W columns to the left.
    left = np.full((AY, w + off + CELL_W, 2), -1)
    right = left.copy()
    left[:, :w + off] = band
    right[:, CELL_W:] = band
    (ca, oa), (cb, ob) = colour(left), colour(right)
    cut = best_cut(ca, cb, oa, ob, -2, closed=True)
    out = np.zeros((CELL_H, CELL_W, 2), int)
    for y in range(CELL_H):
        x = np.arange(CELL_W) + cut[y % AY] - CELL_W    # columns of the band between its two cuts
        out[y, (x + 2 * y) % CELL_W] = band[y % AY, x]
    if (out < 0).any(): raise ValueError('the drawn diamond does not cover the cell')
    return np.roll(out, (top - corner[0], -(off + corner[1])), (0, 1))


def ground(src, stem, upper, lower, corner):
    rgb, solid = sheet(src, stem)
    at = lattice_tile(rgb, inset(solid, upper, lower), corner)
    return np.dstack([rgb[at[..., 0], at[..., 1]], np.full((CELL_H, CELL_W), 255, np.uint8)])


# ---------------------------------------------------------------- crops

def shift(a, dx, dy):
    """The picture moved by whole pixels on the same canvas."""
    out = np.zeros_like(a)
    h, w = a.shape[:2]
    out[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = \
        a[max(0, -dy):h + min(0, -dy), max(0, -dx):w + min(0, -dx)]
    return out


def take_in(a, dx, dy, skew):
    """Makes a drawn plot narrower along one cell axis: the part right of a minimum-error cut moves by (dx, dy) towards
    the part left of it, so the drawn edges and corners all stay. The cut follows the other axis; skew as in best_cut."""
    h, w = a.shape[:2]
    wide, x0 = w + 2 * h, 0 if skew > 0 else -2 * h
    left = shear(a, skew, wide, x0, 0)
    right = shear(shift(a, dx, dy), skew, wide, x0, 0)
    ink = [np.dstack([p[..., :3] * (p[..., 3:] > 0), p[..., 3]]).astype(float) for p in (left, right)]
    # the cut may run anywhere across the middle of the plot: only its first and last quarter are fixed to one side
    solid = (left[..., 3] > 0) | (right[..., 3] > 0)
    xs = np.nonzero(solid.any(0))[0]
    col = np.arange(wide)[None, :].repeat(h, 0)
    q = (xs[-1] - xs[0]) // 4
    cut = best_cut(ink[0], ink[1], col < xs[-1] - q, col > xs[0] + q, skew)
    joined = np.where((col < cut[:, None])[..., None], left, right)
    return shear(joined, -skew, w, -x0, 0)


def clean_rim(raw, solid, off=14):
    """The plants of a crop with the magenta taken out of their rim and of the gaps between them. Such a pixel is a mix
    t * magenta + (1 - t) * C and has a colour the inside of the plot does not have: it gets the art colour C that
    explains it best, or goes when it is mostly background. Every new colour is one the inside of the drawing has."""
    core = solid.copy()
    for _ in range(3): core = core & np.roll(core, 1, 0) & np.roll(core, -1, 0) & np.roll(core, 1, 1) & np.roll(core, -1, 1)
    _, first, count = np.unique(raw[core] // 4, axis=0, return_index=True, return_counts=True)
    art = raw[core][first[count > 3]].astype(float)  # the colours the inside uses often, one per 4 levels
    a = np.dstack([raw, np.where(solid, 255, 0).astype(np.uint8)])
    a[~solid] = 0
    ys, xs = np.nonzero(solid)
    seen, which = np.unique(raw[ys, xs], axis=0, return_inverse=True)
    which = which.reshape(-1)
    ts = np.arange(0, 0.95, 0.05)
    mixes = ts[:, None, None] * np.array([255.0, 0, 255.0]) + (1 - ts)[:, None, None] * art[None]
    for k, c in enumerate(seen.astype(float)):
        if np.sqrt(((art - c) ** 2).sum(-1)).min() <= off: continue
        miss = np.sqrt(((mixes - c) ** 2).sum(-1)) + 20 * ts[:, None]
        t, i = np.unravel_index(np.argmin(miss), miss.shape)
        if ts[t] < 0.08: continue  # a rare colour of the drawing, no magenta in it
        a[ys[which == k], xs[which == k]] = 0 if ts[t] > 0.5 else (*art[i], 255)
    return a


def standing_crop(src, stem):
    """A plot of standing grain, taken in from the drawn 222 x 115 diamond to the 204 x 102 cell with all its drawn edges:
    the ears along the back, the stalks and the strip of soil along the front."""
    raw, solid = sheet(src, stem)
    a = clean_rim(raw, solid)
    ys, xs = np.nonzero(solid)
    drawn_w = xs.max() + 1 - xs.min()
    a = take_in(a, -(drawn_w - CELL_W) // 2, -6, 2)     # along cell +x: the lower right part moves up left
    a = take_in(a, -(drawn_w - CELL_W) // 2, 7, -2)     # along cell +y: the upper right part moves down left
    return plot(a)


def plot(a):
    """Cuts a plot along the two front edges of the cell diamond and anchors it at the front corner. The drawn edges are
    a little steeper than 2:1, so the plot sits one texel lower and the diamond trims the corner."""
    ys, xs = np.nonzero(a[..., 3])
    front, middle = ys.max(), (xs.min() + xs.max() + 1) // 2
    a = np.pad(a, ((0, 0), (CELL_W, CELL_W), (0, 0)))[:front, middle + CELL_W - AX:middle + CELL_W + AX]
    yy, xx = np.mgrid[0:front, 0:CELL_W]
    outside = (front - yy - 0.5) < np.abs(xx + 0.5 - AX) / 2
    a = a.copy()
    a[outside] = 0
    # the drawn front edge misses a few texels of the cell near a corner: repeat the soil above them, or grass shows there
    for y, x in np.argwhere(~outside & (yy >= front - AY) & (a[..., 3] == 0)): a[y, x] = a[y - 1, x]
    a = a[np.nonzero(a[..., 3].any(1))[0][0]:]
    return a, (AX, a.shape[0] - 1), 'building'


def young_crop(src, stem):
    """A plot of sprouts in open soil. They stand lower than the back edge, so no plot hides the front edge of the one
    behind it: the plot is a cell of a texture that repeats, and any block of plots shows that texture unbroken."""
    cell = np.roll(ground(src, stem, 2, 13, FIELD_CORNER), AX, 1)  # the cell's back corner to the top middle
    cell[~iso.diamond_mask(CELL_W, CELL_H)] = 0
    return cell, (AX, CELL_H - 1), 'building'


def build(src):
    out = {name: (ground(src, *how), (0, 0), 'ground') for name, how in GROUND.items()}
    out['crop_young'] = young_crop(src, '54-crop-young-204-cell')
    out['crop_tall'] = standing_crop(src, '53-crop-tall-204-cell')
    out['crop_ripe'] = standing_crop(src, '52-crop-ripe-204-cell')
    return out
