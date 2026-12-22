"""Everything that stands or walks, cut at true size: one texel is 1/34 m of height, a person is 58 texels tall.

How a frame is made (deterministic):
1. sample() reads a sheet on its own drawn pixel lattice (pitch and phase measured per sheet), so the pixels are the ones
   that were drawn and not a blend of two neighbours;
2. key() removes the magenta: a pixel is background when most of it is magenta; what is left at the rim gets its magenta
   share subtracted, and inside the art only the few pixels it has tinted are changed;
3. cells() splits the sheet into its subjects, with every detached bit (a piece of bowstring) kept with its owner;
4. reduce() brings the drawn pixels to true size where the sheet is drawn larger. Every texel takes the colour of one drawn
   pixel under it: dark lines win their texel, thin light details (eyes, strings) are carried over one by one, and otherwise
   the most typical colour is taken. No colour is mixed and nothing is painted.
Sheets 05, 28 and 29b already have the right size and are used pixel for pixel.
"""
from pathlib import Path

import numpy as np
from PIL import Image

import iso_common as iso

LUM = np.array([.30, .59, .11])

# sheet: (file px per sampled px, y of the first pixel edge). Sheets 19, 22, 23 and 24 have no even lattice (they were
# resized after drawing), so they are read finer than they were drawn and the reduction does the rest.
SHEETS = {
    '05-villager': (1376 / 240, 2.87), '07-demon': (1376 / 480, 0), '08-sheep': (1376 / 480, 0), '09-deer': (1376 / 480, 0),
    '11-wolf': (1376 / 480, 0), '19-lamb-fawn': (2.0, 0), '19b-lamb-fawn-back': (2.434, 1.75), '20-pup-kit': (2.546, 0),
    '21-tame-wolf': (2.8, 0), '22-rabbit-true-size': (2.0, 0), '23-child-true-size': (2.0, 0),
    '24-demon-child-true-size': (2.0, 0), '25-guard-true-size': (3.5, 0), '26-archer-guard-true-size': (3.5, .7),
    '27-crossbow-guard-true-size': (3.5, .35), '28-dragon-true-size-idle': (2.8, 0),
    '29b-dragon-true-size-idle-back': (2.8, 0),
}
# sheet: (rows x columns, part of the sheet to read in file px). The part leaves out the reference villager and lying rows.
LAYOUT = {
    '08-sheep': ((4, 7), None), '11-wolf': ((3, 7), None), '19-lamb-fawn': ((4, 7), None), '20-pup-kit': ((4, 7), None),
    '22-rabbit-true-size': ((4, 7), (170, 0, 1344, 756)), '23-child-true-size': ((2, 5), (175, 0, 1344, 600)),
    '24-demon-child-true-size': ((2, 5), (175, 0, 1344, 600)),
}
STRINGS = {'26-archer-guard-true-size', '27-crossbow-guard-true-size'}  # sheets with one-pixel bowstrings on the magenta
WALK = ['idle', 'walk_0', 'walk_1', 'walk_2', 'walk_3']


def row(r, mirror=False, cols=range(7)):
    return [(r, c, mirror) for c in cols]


CROSSBOW = [0, 1, 2, 3, 2, 4, 5, 6]  # three walk frames are drawn: played 1, 2, 3, 2
HOP = [0, 1, 2, 1, 0, 5, 6]  # the rabbits' back rows turn to the front in columns 3 and 4: crouch, leap, land, sit
# species: (file px per texel, columns, front (sheet, picks), back (sheet, picks)). A pick is (row, column, mirror); front
# looks down-right and back up-right, so what is drawn the other way is mirrored. Not every sheet keeps to its rows:
# the human's and the demon's back rows turn up-left in some columns, the demon's column 2 there is a front view, and so
# are the back rows' eating and biting wolf and grazing and resting sheep (no true ones are drawn). The fawn's front row
# turns its back in columns 2 to 4, so its front walk is the one step drawn and the standing frame in turn.
# Scale: people 58 texels (the demon 57 from the front with his horns, 54 without), sheep 34,
# deer 53 to the ears (it has no antlers), wolves 31; children and rabbits by the reference villager on their sheet.
SPECIES = {
    'human': (1376 / 240, WALK + ['work', 'attack'], ('05-villager', row(0)),
              ('05-villager', [(1, 0, True), (1, 1, False), (1, 2, False), (1, 3, False), (1, 4, True), (1, 5, False), (1, 6, False)])),
    # drawn a tenth smaller than the villager, whose build it is meant to have: read at 5.14 instead of 5.73
    'demon': (5.14, WALK + ['work', 'attack'], ('07-demon', row(0)),
              ('07-demon', [(1, 0, True), (1, 1, False), (1, 3, False), (1, 4, True), (1, 3, False), (1, 5, True), (1, 6, False)])),
    'guard': (5.1, WALK + ['alert', 'attack'], ('25-guard-true-size', row(0)), ('25-guard-true-size', row(1))),
    'archer': (5.1, WALK + ['aim', 'shoot'], ('26-archer-guard-true-size', row(0)), ('26-archer-guard-true-size', row(1))),
    'crossbow': (5.1, WALK + ['aim', 'shoot', 'reload'], ('27-crossbow-guard-true-size', row(0, cols=CROSSBOW)),
                 ('27-crossbow-guard-true-size', row(1, cols=CROSSBOW))),
    'child': (5.645, WALK, ('23-child-true-size', row(0, cols=range(5))), ('23-child-true-size', row(1, cols=range(5)))),
    'demonchild': (5.645, WALK, ('24-demon-child-true-size', row(0, cols=range(5))),
                   ('24-demon-child-true-size', row(1, cols=range(5)))),
    'sheep': (1376 / 288, WALK + ['graze', 'rest'],
              ('08-sheep', [(1, 0, False), (1, 2, False), (1, 3, False), (1, 4, False), (1, 1, True), (1, 5, True), (1, 6, False)]),
              ('08-sheep', row(2, True, range(6)) + [(2, 6, False)])),
    'deer': (1376 / 288, WALK + ['graze', 'alert'], ('09-deer', row(0)), ('09-deer', row(1, True))),
    'wolf': (1376 / 240, WALK + ['eat', 'attack'], ('11-wolf', row(0)),
             ('11-wolf', row(1, True, range(5)) + [(1, 5, False), (1, 6, False)])),
    'tamewolf': (5.6, WALK + ['eat', 'attack'], ('21-tame-wolf', row(0)),
                 ('21-tame-wolf', [(1, 0, True), (1, 1, False)] + row(1, True, range(2, 7)))),
    'rabbit': (5.64, WALK + ['graze', 'alert'], ('22-rabbit-true-size', row(0)), ('22-rabbit-true-size', row(1, cols=HOP))),
    'kit': (5.64, WALK + ['graze', 'alert'], ('22-rabbit-true-size', row(2)), ('22-rabbit-true-size', row(3, cols=HOP))),
    'lamb': (8.1, WALK + ['graze', 'rest'],
             ('19-lamb-fawn', [(0, 0, False), (0, 1, False), (1, 2, False), (1, 3, False), (1, 4, False), (0, 5, True), (1, 6, False)]),
             ('19b-lamb-fawn-back', row(0))),
    'fawn': (5.4, WALK + ['graze', 'alert'],
             ('19-lamb-fawn', [(2, 0, False), (2, 1, False), (2, 0, False), (2, 1, False), (2, 0, False), (2, 5, True), (2, 6, False)]),
             ('19b-lamb-fawn-back', row(1))),
    'pup': (8.6, WALK + ['eat', 'attack'], ('20-pup-kit', row(0)), ('20-pup-kit', row(1))),
}
# 19b is drawn larger than 19: these make the young as big beside the adult from behind as from the front (by area)
BACK_SCALE = {'lamb': 9.72, 'fawn': 7.02}
# texels by which something held or eaten reaches below the feet
BELOW_FEET = {'human_front_work': 2, 'wolf_front_eat': 2, 'wolf_back_eat': 2, 'crossbow_front_reload': 1}
BIPEDS = {'human', 'demon', 'guard', 'archer', 'crossbow', 'child', 'demonchild'}


def sample(path, pitch, y0=0.0):
    """The sheet on its drawn lattice: the median of the middle of every drawn pixel."""
    im = np.asarray(Image.open(path).convert('RGB'))
    k = max(1, int(pitch / 2))

    def points(n, first):
        c = np.arange((first - pitch if first > .3 * pitch else first) + pitch / 2, n - .2, pitch)
        return np.clip((c[:, None] + np.arange(k) - (k - 1) / 2).astype(int), 0, n - 1)

    t = im[points(im.shape[0], y0)][:, :, points(im.shape[1], 0.0)]
    h, _, w, _, _ = t.shape
    return np.median(t.transpose(0, 2, 1, 3, 4).reshape(h, w, k * k, 3), axis=2).astype(np.uint8)


def near(m, r):
    """Pixels within r of a set pixel (square reach); outside the picture counts as unset."""
    h, w = m.shape
    p, out = np.pad(m, r), np.zeros_like(m)
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1): out |= p[r + dy:r + dy + h, r + dx:r + dx + w]
    return out


def key(rgb, strings=False):
    """Magenta to alpha. For a neutral colour C a blend is t * magenta + (1 - t) * C, so t is read from how far red and blue
    both rise above green. Outlines and bowstrings are neutral and come back as drawn; coloured art has no such rise and is
    left alone. A light pixel with much magenta in it was a blend with a colour, which this cannot undo: it takes the colour
    of a clean neighbour, at the rim the darkest (the outline), inside the one most like it. Only on a sheet with `strings`
    may it be a bowstring, which stays."""
    f = rgb.astype(float)
    t = np.clip((np.minimum(f[..., 0], f[..., 2]) - f[..., 1]) / 255, 0, 1)
    solid = t < .55
    rim = near(~solid, 2)
    u = np.where(solid & ((rim & (t > .02)) | (t > .08)), t, 0)[..., None]
    c = np.clip((f - u * np.array([255., 0, 255.])) / (1 - u) + .5, 0, 255)
    string = strings & (f[..., 1] >= 60) & (f[..., 0] + f[..., 2] >= 380)
    c = np.where((string & (t > .12))[..., None], c[..., 1:2], c)  # a string is grey: what tint is left is magenta too
    clean = solid & (t < .06)
    lum = c @ LUM
    for y, x in np.argwhere(solid & (t > np.where(rim, .12, .08)) & ~string & (lum > 60)):
        by = [(yy, xx) for yy in range(max(y - 1, 0), y + 2) for xx in range(max(x - 1, 0), x + 2)
              if yy < solid.shape[0] and xx < solid.shape[1] and clean[yy, xx]]
        if by: c[y, x] = c[min(by, key=lambda p: lum[p] if rim[y, x] else abs(lum[p] - lum[y, x]))]
        elif rim[y, x]: solid[y, x] = False
    return np.dstack([c, np.where(solid, 255, 0)]).astype(np.uint8)


def cells(a, rows, cols):
    """The rows x cols subjects of a sheet, [row][column]: the biggest blobs, each with the small bits inside its box."""
    found = sorted(iso.blobs(a[..., 3] > 0), key=len, reverse=True)
    main = [np.array(b) for b in found[:rows * cols]]
    if len(main) < rows * cols or len(main[-1]) < .25 * len(main[0]): raise ValueError('sheet does not hold its subjects')
    boxes = [(*b.min(0), *b.max(0)) for b in main]
    for bit in found[rows * cols:]:
        cy, cx = np.mean(bit, axis=0)
        home = [i for i, (y0, x0, y1, x1) in enumerate(boxes) if y0 - 3 <= cy <= y1 + 3 and x0 - 3 <= cx <= x1 + 3]
        if home and len(bit) > 1:
            i = min(home, key=lambda i: np.abs(main[i] - (cy, cx)).sum(1).min())
            main[i] = np.vstack([main[i], bit])
    order = sorted(range(len(main)), key=lambda i: boxes[i][0] + boxes[i][2])
    grid = [sorted(order[r * cols:(r + 1) * cols], key=lambda i: boxes[i][1]) for r in range(rows)]
    return [[iso.cut(a, map(tuple, main[i])) for i in line] for line in grid]


LINE = {'lamb_back': 100}  # its wool is outlined in mid brown, lighter than rim_dark() takes for a line


def rim_dark(a):
    """How dark this drawing's outline is: the brightness below which a pixel counts as line."""
    solid = a[..., 3] > 0
    p = np.pad(solid, 1)
    inner = p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:]
    return float(np.clip(np.median((a[..., :3] @ LUM)[solid & ~inner]) + 14, 40, 80))


def details(a, f, dark):
    """Drawn pixels that a reduction would lose, each to be carried over to the texel it lies in: strokes one pixel wide on
    the background and light specks one pixel wide inside the art (a glowing eye, a string over a coat), marked 1, and the
    middle of every small dark mark on something light (an eye), marked 2."""
    solid = a[..., 3] > 0
    h, w = solid.shape
    lum = np.where(solid, a[..., :3] @ LUM, np.nan)
    p = np.pad(lum, 2, constant_values=np.nan)
    around = np.stack([p[2 + dy:2 + dy + h, 2 + dx:2 + dx + w] for dy in range(-2, 3) for dx in range(-2, 3)])
    mid = np.nanmedian(np.where(np.isnan(around).all(0), 0, around), axis=0)
    lum = np.nan_to_num(lum)

    def thin(m):  # not part of any 2 x 2 block
        q = np.pad(m, 1)
        block = q[:-1, :-1] & q[1:, :-1] & q[:-1, 1:] & q[1:, 1:]
        return m & ~(block[:-1, :-1] | block[1:, :-1] | block[:-1, 1:] | block[1:, 1:])

    keep = (thin(solid) | thin(solid & (lum - mid > 55))).astype(np.uint8)
    inner = solid & ~near(np.pad(~solid, 1, constant_values=True), 1)[1:-1, 1:-1]
    for mark in iso.blobs(solid & (lum < dark)):
        if not .3 * f * f <= len(mark) <= 2.5 * f * f + 1: continue
        ys, xs = np.array(mark).T
        if not inner[ys, xs].all(): continue
        spot = np.zeros_like(solid)
        spot[ys, xs] = True
        ring = near(spot, 1) & ~spot
        if lum[ring].mean() - lum[spot].mean() < 45: continue
        i = np.hypot(ys - ys.mean(), xs - xs.mean()).argmin()
        keep[ys[i], xs[i]] = 2
    return keep


def typical(t, c, group):
    """Of the pixels of `group` under each texel, the one nearest to their median colour."""
    ranked = np.sort(np.where(group[..., None], c, 999), axis=2)
    middle = np.take_along_axis(ranked, (group.sum(2) // 2)[..., None, None], 2)
    best = np.where(group, np.abs(c - middle).sum(-1), 9999).argmin(2)
    return np.take_along_axis(t, best[:, :, None, None], 2)[:, :, 0].copy()


def reduce(a, f, ox, oy, dark, keep):
    """Brings a drawn frame to true size, f drawn pixels to the texel; (ox, oy) is where the first texel starts."""
    h, w = a.shape[:2]
    n = 4 if f <= 2 else int(np.ceil(1.6 * f))
    H, W = int(np.ceil((h - oy) / f - 1e-6)), int(np.ceil((w - ox) / f - 1e-6))
    s = (np.arange(n) + .5) / n  # n x n points in every texel, each on one drawn pixel
    ys = np.floor(oy + (np.arange(H)[:, None] + s) * f).astype(int)
    xs = np.floor(ox + (np.arange(W)[:, None] + s) * f).astype(int)
    t = a[np.clip(ys, 0, h - 1)][:, :, np.clip(xs, 0, w - 1)].copy()
    inside = ((ys >= 0) & (ys < h))[:, :, None, None] & ((xs >= 0) & (xs < w))[None, None]
    t[..., 3] = np.where(inside, t[..., 3], 0)
    t = t.transpose(0, 2, 1, 3, 4).reshape(H, W, n * n, 4)
    solid, c = t[..., 3] > 0, t[..., :3].astype(np.int32)
    line = solid & (c @ LUM < dark)
    group = np.where((line.sum(2) >= (.38 if f < 2.5 else .5) * np.maximum(solid.sum(2), 1))[..., None], line, solid & ~line)
    group = np.where(group.any(2)[..., None], group, solid)
    out = typical(t, c, group)
    full = solid.mean(2) >= .5
    out[..., 3] = np.where(full, 255, 0)
    # a texel on the silhouette that has some outline under it shows it, or the outline would come out dashed
    p = np.pad(full, 1)
    edge = full & ~(p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:]) & (out[..., :3] @ LUM >= dark) & line.any(2)
    out[edge, :3] = typical(t[edge][None], c[edge][None], line[edge][None])[0, :, :3]
    # where two details share a texel the lighter one shows, but an eye before anything else
    for y, x in sorted(np.argwhere(keep).tolist(), key=lambda p: (keep[p[0], p[1]], a[p[0], p[1], :3] @ LUM)):
        out[int((y + .5 - oy) / f), int((x + .5 - ox) / f)] = a[y, x]
    return out


def weight(a):
    """How much each drawn pixel matters when a pixel phase is chosen: the more it differs from what is around it."""
    lum = np.where(a[..., 3] > 0, a[..., :3] @ LUM, 100)
    p = np.pad(lum, 2, mode='edge')
    h, w = lum.shape
    mean = sum(p[2 + dy:2 + dy + h, 2 + dx:2 + dx + w] for dy in range(-2, 3) for dx in range(-2, 3)) / 25
    return 1 + np.minimum(np.abs(lum - mean) / 20, 4)


def misfit(a, s, f, ox, oy, heavy):
    """How far the reduced frame is from the drawing."""
    h, w = a.shape[:2]
    y = np.clip(((np.arange(h) + .5 - oy) / f).astype(int), 0, s.shape[0] - 1)
    x = np.clip(((np.arange(w) + .5 - ox) / f).astype(int), 0, s.shape[1] - 1)
    u, v = s[y][:, x].astype(float), a.astype(float)
    u[..., :3] *= u[..., 3:] / 255
    v[..., :3] *= v[..., 3:] / 255
    return (np.abs(u - v).sum(-1) * heavy).mean()


def shift(ref, a):
    """Where frame `a` lies over `ref`, so that head and body coincide: (dy, dx) to add to a's coordinates."""
    pad = 10
    r = np.zeros((max(ref.shape[0], a.shape[0]) + 2 * pad, max(ref.shape[1], a.shape[1]) + 2 * pad, 4))
    r[pad:pad + ref.shape[0], pad:pad + ref.shape[1]] = ref
    r[..., :3] *= r[..., 3:] / 255
    b = a.astype(float)
    b[..., :3] *= b[..., 3:] / 255
    h, w = b.shape[:2]
    cost = {}
    for dy in range(0, r.shape[0] - h + 1):
        for dx in range(0, r.shape[1] - w + 1):
            if abs(dy - pad) > 8: continue
            over = r[dy:dy + h, dx:dx + w]
            cost[dy - pad, dx - pad] = np.abs(over - b).sum() + r.sum() - over.sum()
    return min(cost, key=cost.get)


def feet(a, biped):
    """The middle between the outermost feet, in drawn pixels. A biped's feet are the wide runs, not a spear's butt, and
    lie below the tip of a demon child's tail."""
    h = a.shape[0]
    span = []
    for y in range(int(h * (.9 if biped else .72)), h):
        xs = np.nonzero(a[y, :, 3])[0]
        for run in np.split(xs, np.nonzero(np.diff(xs) > 1)[0] + 1):
            if len(run) >= (.055 * h if biped else 1): span += [run[0], run[-1]]
    return (min(span) + max(span) + 1) / 2


def contacts(a):
    """Where the feet touch the ground: the lowest pixel of each, as (column, row). A foot is a place where the outline
    seen from below reaches lower than on either side."""
    low = [int(np.nonzero(c)[0][-1]) if c.any() else -1 for c in a[..., 3].T]
    runs = np.split(np.arange(len(low)), np.nonzero(np.diff(low))[0] + 1)
    ends = [-1] + [low[r[0]] for r in runs] + [-1]
    return [((r[0] + r[-1]) / 2, low[r[0]]) for r, before, after in zip(runs, ends, ends[2:]) if low[r[0]] > max(before, after)]


# Rabbits sit on their whole underside: texels from its front edge to its middle.
SITS = {'rabbit': 3, 'kit': 2}


def footing(sprite, anchor, look):
    """(how far the middle between the feet lies above the lowest one, radius of the round shadow that takes them all in),
    in texels. The ground is seen at half its depth."""
    h, w = sprite.shape[:2]
    feet = [(x - anchor[0], y - anchor[1]) for x, y in contacts(sprite)]
    # not a spear's butt, a tail or a head hanging low
    feet = [(x, y) for x, y in feet if (abs(x) <= 9 and y >= -5 if look in BIPEDS else y >= -.42 * h)]
    lift = SITS.get(look) or max(2 if look in BIPEDS else 0, round(-min(y for _, y in feet) / 2))  # a boot alone is 4 deep
    if look in SITS: return lift, round(w / 2)
    return lift, round(1.25 * max(np.hypot(x, 2 * (y + lift)) for x, y in feet) + 3)


def phases(f, n=3):
    return [(-i * f / n, -j * f / n) for j in range(n) for i in range(n)]


def fit(a, f, foot, tries, line=None):
    """Reduces one frame with the best of the given pixel phases. Returns (sprite, anchor)."""
    if f > 1.01:
        dark = line or rim_dark(a)
        keep, heavy = details(a, f, dark), weight(a)
        made = [(reduce(a, f, ox, oy, dark, keep), ox, oy) for ox, oy in tries]
        a, ox, oy = min(made, key=lambda m: misfit(a, m[0], f, m[1], m[2], heavy)) if len(made) > 1 else made[0]
    else: ox = 0
    ys, xs = np.nonzero(a[..., 3])
    out = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy()
    out[out[..., 3] == 0] = 0
    return out, (int(np.floor((foot - ox) / f)) - int(xs.min()), out.shape[0] - 1)


def walk_phase(drawn, moved, f, line=None):
    """One pixel phase for the whole walk, so that the head keeps its look from step to step: the best over all frames."""
    cost, parts = {}, {}
    for col in moved:
        a, dark = drawn[col], line or rim_dark(drawn[col])
        parts[col] = (a, dark, details(a, f, dark), weight(a))
    for ox, oy in phases(f):
        for col, (dy, dx) in moved.items():
            a, dark, keep, heavy = parts[col]
            x, y = -((dx - ox) % f), -((dy - oy) % f)
            cost[ox, oy] = cost.get((ox, oy), 0) + misfit(a, reduce(a, f, x, y, dark, keep), f, x, y, heavy)
    return min(cost, key=cost.get)


def build(src):
    src, sheets, out = Path(src), {}, {}

    def sheet(name):
        if name not in sheets:
            pitch, y0 = SHEETS[name]
            rgb = sample(src / f'{name}.png', pitch, y0)
            # a pink smudge lies on this archer's face in his second step: he gets the face of the fourth, the same head
            if name == '26-archer-guard-true-size': rgb[25:30, 129:136] = rgb[25:30, 234:241]
            a = key(rgb, name in STRINGS)
            (rows, cols), part = LAYOUT.get(name, ((2, 7), None))
            if part:
                x0, y0, x1, y1 = (round(v / pitch) for v in part)
                a = a[y0:y1, x0:x1]
            sheets[name] = cells(a, rows, cols)
        return sheets[name]

    for sp, (k, columns, front, back) in SPECIES.items():
        for facing, (name, picks) in (('front', front), ('back', back)):
            f = (BACK_SCALE.get(sp, k) if facing == 'back' else k) / SHEETS[name][0]
            drawn = {col: sheet(name)[r][c][:, ::-1] if m else sheet(name)[r][c] for col, (r, c, m) in zip(columns, picks)}
            # the four walk frames are laid over the first one: one pixel phase and one ground point for all of them
            lead = drawn['walk_0']
            moved = {col: shift(lead, a) if col != 'walk_0' else (0, 0) for col, a in drawn.items() if col.startswith('walk')}
            middle = np.mean([feet(drawn[c], sp in BIPEDS) + dx for c, (_, dx) in moved.items()])
            line = LINE.get(f'{sp}_{facing}')
            ox, oy = walk_phase(drawn, moved, f, line) if f > 1.01 else (0, 0)
            for col, a in drawn.items():
                if col in moved:
                    dy, dx = moved[col]
                    s, at = fit(a, f, middle - dx, [(-((dx - ox) % f), -((dy - oy) % f))], line)
                else: s, at = fit(a, f, feet(a, sp in BIPEDS), phases(f), line)
                full = f'{sp}_{facing}_{col}'
                out[full] = (s, (at[0], at[1] - BELOW_FEET.get(full, 0)), 'creature')
            # A creature stands on the middle between its feet, not on the lowest: there its shadow lies.
            lift, _ = footing(*out[f'{sp}_{facing}_idle'][:2], sp)
            for col in columns:
                s, (x, y), kind = out[f'{sp}_{facing}_{col}']
                out[f'{sp}_{facing}_{col}'] = (s, (x, y - lift), kind)

    # the dragon's ground point in file px: the middle between its four feet, where its shadow lies
    for facing, name, ground in (('front', '28-dragon-true-size-idle', (817, 622)), ('back', '29b-dragon-true-size-idle-back', (702, 545))):
        pitch, y0 = SHEETS[name]
        a = key(sample(src / f'{name}.png', pitch, y0))
        body = np.array(max(iso.blobs(a[..., 3] > 0), key=len))  # the dragon; the rest is the reference villager
        top, left = body.min(0)
        out[f'dragon_{facing}_idle'] = (iso.cut(a, map(tuple, body)), (int(ground[0] / pitch) - int(left), int(ground[1] / pitch) - int(top)), 'creature')
    return out


def shadows(sprites):
    """{look: radius in texels of the shadow it stands in}, the same for every frame."""
    out = {'dragon': 120}  # its feet only: head and tail reach far beyond them
    for look in SPECIES:
        out[look] = max(footing(s, (x, max(y for _, y in contacts(s))), look)[1] for s, (x, _), _ in (sprites[f'{look}_{f}_idle'] for f in ('front', 'back')))
    return dict(sorted(out.items()))
