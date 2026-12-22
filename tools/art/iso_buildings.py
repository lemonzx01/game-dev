"""Buildings, trees, scenery and the fence at true size, for the game atlas: one texel = one art pixel = 1/34 m of height.

Every picture is decoded on its own drawn pixel grid. That grid is not even in these generated pictures (it is offset, or
drifts by half a pixel across a house), so the grid lines are placed where the blocks between them are the most uniform.
Each picture has a reference villager. He is 58 texels tall in the game, which gives the picture's true scale:
  * drawn grid within CLOSE of true size: the drawn pixels are used one to one (crisp);
  * otherwise whole pixel columns and rows are repeated, the ones where a repeat shows least, until the size is right.
The one exception is the stand-in cottage (THATCH_39).
Nothing is blended, outlined or painted on: every texel is a colour of the drawing. Only two things are filled in, with
colours from beside them: 51 wall pixels behind the villager's head (cottage_39) and pinholes in crowns (close_specks).

build(src) -> {name: (rgba, (anchor x, anchor y), kind)}. Anchors: a building's front (lowest) footprint corner; the middle
of the base of a tree or prop; the middle of the edge at ground level for the fence.
"""
from pathlib import Path

import numpy as np
from PIL import Image

import iso_common as iso

PERSON = 58           # texels, the reference villager's true height
CLOSE = 0.06          # a drawn grid this near to true size is used as it is
MAGENTA = (255, 0, 255)
COARSE = 4            # image px per cell of the rough mask that finds the subjects

# name: (picture, image px per drawn pixel; None: about 180 of them across, as in all the tall pictures of this set). The
# subject is the largest thing in the picture beside the villager.
BUILDINGS = {
    'house_thatch': ('39d-cottage-204-cell', None),   # arrives later; until then THATCH_39 stands in
    'house_slate': ('40b-house-slate-204-cell', 8.44),
    'house_tile': ('41k-house-tile-204-cell', None),  # arrives later; until then there is no house_tile
    'storehouse': ('44b-storehouse-204-cell', 8.5),
    'site_1': ('47-site-1-footing-204-cell', 8.5),
    'site_2': ('46-site-2-wall-frame-204-cell', 8.5),
    'site_3': ('45-site-3-roof-frame-204-cell', 8.5),
    'well': ('42-well-204-cell', 8.5),
    'stall': ('43-market-stall-204-cell', 8.5),
}
LATER = ('house_thatch', 'house_tile')
# The stand-in cottage: its house is drawn on a 270 x 480 grid, finer than its villager, who touches it (cottage_39). It is
# used on that grid, 15 % larger than he says: it fits the cell and loses no drawn pixel, and its door, drawn low, is 44
# texels instead of 38. THATCH_SIZE = 0.871 gives the villager's scale.
THATCH_39, THATCH_SIZE = '39-cottage-204-cell', 1

# No plinth to fit: the front of the well's ring and the foot of the stall's front post, in drawn pixels (both are crisp).
FRONT = {'well': (37, 107), 'stall': (30, 111)}

# picture: [(name, its order from the left (villager last), image px per drawn pixel, the middle of its base in drawn
# pixels: columns from the left, rows up from the lowest pixel)]. The base's middle is the trunk's axis and the row halfway
# between the front and the back of the roots (or of the ground a bush or rock covers): the front root reaches lower.
SCENERY = {
    '32-oak-ages-true-size': [('oak_0', 0, 11.47, (8, 1)), ('oak_1', 1, 11.47, (22, 2)), ('oak_2', 2, 7.2, (70, 12))],
    '31-oak-true-size': [('oak_3', 0, 11.47, (66, 11))],
    '33-pine-ages-true-size': [('pine_0', 1, 11.47, (11, 1)), ('pine_1', 2, 11.47, (21, 2)), ('pine_2', 3, 11.47, (29, 4))],  # 0: a stray oak sprig
    '34-pine-mature-true-size': [('pine_3', 0, 7.24, (96, 10))],
    '48c-berry-bushes-stump-204-cell': [('berry_full', 0, 8.5, (37, 9)), ('berry_bare', 1, 8.5, (37, 9)), ('stump', 2, 8.5, (30, 10))],
    '49-boulders-reeds-204-cell': [('boulders', 0, 8.5, (49, 20)), ('reeds', 1, 8.5, (35, 6))],
}


# ---- decoding ----

def load(src, stem):
    return np.asarray(Image.open(Path(src) / f'{stem}.png').convert('RGB')).astype(int)


def grid_lines(strip, pitch, stiff=0.05):
    """Where the drawn pixel columns of `strip` (rows x width x 3) begin and end: steps of about `pitch` px chosen so that
    the colours inside the blocks vary least (dynamic programming over the whole width). `stiff` keeps the steps even
    where the picture is flat and gives no hint."""
    s = strip[::max(1, len(strip) // 300)].astype(float)
    n = s.shape[1]
    c = np.concatenate([np.zeros((len(s), 1, 3)), s.cumsum(1)], 1)
    c2 = np.concatenate([[0], (s ** 2).sum((0, 2)).cumsum()])
    stiff *= (c2[n] - (c[:, n] ** 2).sum() / n) / n
    steps = [q for q in range(int(pitch) - 1, int(pitch) + 3) if q > 1 and abs(q - pitch) < 1.6]
    spread = {q: c2[q:] - c2[:-q] - ((c[:, q:] - c[:, :-q]) ** 2).sum((0, 2)) / q + stiff * (q - pitch) ** 2 for q in steps}
    first = max(steps)
    best, back = np.zeros(n + 1), np.zeros(n + 1, int)
    for end in range(first, n + 1):
        best[end], back[end] = min((best[end - q] + spread[q][end - q], end - q) for q in steps)
    end = n - first + 1 + int(np.argmin(best[n - first + 1:]))
    out = [end]
    while end >= first:
        end = int(back[end])
        out.append(end)
    return np.array(out[::-1])


def decode(im, box, pitch):
    """The part of a picture inside `box` at one pixel per drawn pixel (the median of each block's middle), and the mean
    size of a drawn pixel in image px."""
    x0, y0, x1, y1 = box
    pad = int(2 * pitch)
    s = im[max(0, y0 - pad):y1 + pad, max(0, x0 - pad):x1 + pad]
    xs, ys = grid_lines(s, pitch), grid_lines(s.transpose(1, 0, 2), pitch)
    w = max(1, round(pitch / 2))
    middle = lambda e: np.floor((e[:-1] + e[1:] - w) / 2 + 0.5).astype(int)[:, None] + np.arange(w)
    blocks = s[middle(ys)[:, None, :, None], middle(xs)[None, :, None, :]]
    rgb = np.median(blocks.reshape(len(ys) - 1, len(xs) - 1, -1, 3), axis=2).astype(np.uint8)
    return rgb, ((xs[-1] - xs[0]) / (len(xs) - 1) + (ys[-1] - ys[0]) / (len(ys) - 1)) / 2


def near(mask, r=1):
    """The mask grown by r pixels in all eight directions."""
    for _ in range(r):
        p = np.pad(mask, 1)
        mask = np.any([np.roll(p, (dy, dx), (0, 1)) for dy in (-1, 0, 1) for dx in (-1, 0, 1)], 0)[1:-1, 1:-1]
    return mask


def key(rgb, reds=True):
    """Clears the magenta. The rim pixels that magenta bled into take the colour of the neighbour they are a blend of.
    reds=False: nothing in the picture is red or mauve, so an edge pixel redder than any brown or grey is such a blend too.
    Inside the art nothing is repaired: that would turn red roofs and trunks black."""
    clear = iso.background(rgb)
    out = np.dstack([rgb, np.where(clear, 0, 255).astype(np.uint8)])
    f = rgb.astype(float)
    rim = near(clear) & ~clear
    tint = np.minimum(f[..., 0], f[..., 2]) - f[..., 1]
    bled = ~clear & (tint > 8)  # no art colour has both red and blue well above green
    if not reds: bled |= near(clear, 2) & ~clear & ((tint > 2) | (f[..., 1] * 2 < f[..., 0]))
    seen = f.max(-1) > 40  # a darker pixel is outline and keeps its place whatever is beside it
    for y, x in zip(*np.nonzero(rim | (bled & seen))):
        block = np.s_[max(0, y - 2):y + 3, max(0, x - 2):x + 3]
        pure = f[block][~clear[block] & ~bled[block]]
        if len(pure) == 0: continue
        d = np.array(MAGENTA) - pure
        t = np.clip(((f[y, x] - pure) * d).sum(-1) / (d * d).sum(-1), 0, 1)
        off = np.linalg.norm(f[y, x] - pure - t[:, None] * d, axis=-1)  # a blend lies on the line from a pure colour to magenta
        i = int(np.argmin(off))
        if t[i] > 0.6: out[y, x, 3] = 0
        elif (bled[y, x] and seen[y, x]) or (t[i] > 0.08 and off[i] < 25): out[y, x, :3] = pure[i]
        elif tint[y, x] > 0: out[y, x, :3:2] -= np.uint8(tint[y, x])  # dark outline: only the breath of magenta goes
    return out


def subjects(im):
    """The things in a picture from left to right, the villager last, as (box in image px, rough mask)."""
    h, w = im.shape[:2]
    q = COARSE
    drawn = ~iso.background(im)[:h // q * q, :w // q * q]
    rough = drawn.reshape(h // q, q, w // q, q).mean((1, 3)) > 0.5
    out = []
    for pts in iso.blobs(rough):
        if len(pts) < 60: continue
        ys, xs = np.array(pts).T
        mask = np.zeros_like(rough)
        mask[ys, xs] = True
        out.append(((xs.min() * q, ys.min() * q, (xs.max() + 1) * q, (ys.max() + 1) * q), mask))
    return sorted(out, key=lambda s: s[0][0])


def alone(im, things, i):
    """The picture with every thing but the i-th painted over with magenta."""
    others = near(np.any([m for j, (_, m) in enumerate(things) if j != i], 0), 2)
    hide = np.repeat(np.repeat(others, COARSE, 0), COARSE, 1)
    im = im.copy()
    im[:hide.shape[0], :hide.shape[1]][hide] = MAGENTA
    return im


def villager_scale(im, box):
    """Image px per texel: the villager's height in image px over PERSON."""
    x0, y0, x1, y1 = box
    rows = np.nonzero((~iso.background(im[max(0, y0 - 8):y1 + 8, x0:x1])).sum(1) > 2)[0]
    return (rows[-1] - rows[0] + 1) / PERSON


# ---- size and shape ----

def whole(a):
    """The subject: its largest connected part, without specks."""
    return iso.cut(a, max(iso.blobs(a[..., 3] > 0), key=len))


def close_specks(a, most=3):
    """Closes the enclosed holes of up to `most` pixels in a crown, which would twinkle as dots of ground, with the
    darkest colour beside each. Larger ones are real gaps between branches and stay open."""
    a = a.copy()
    around = np.pad(a, ((1, 1), (1, 1), (0, 0)))
    for hole in iso.blobs(around[..., 3] == 0):
        if len(hole) > most: continue
        for y, x in hole:
            beside = around[y - 1:y + 2, x - 1:x + 2].reshape(-1, 4)
            a[y - 1, x - 1] = min(beside[beside[:, 3] > 0], key=lambda c: int(c[:3].sum()))
    return a


def resize(a, factor):
    """Repeats (or, for a factor under 1, drops) whole columns, then rows, until the drawing is `factor` times as large. In
    each equal stretch it takes the line that is most like one of its neighbours, so single dark lines stay one texel wide
    and edges stay sharp."""
    for axis in (1, 0):
        b = a if axis == 1 else a.transpose(1, 0, 2)
        n = b.shape[1]
        change = round(n * abs(factor - 1))
        v = np.pad(b.astype(float) * (1, 1, 1, 2), ((0, 0), (1, 1), (0, 0)))
        step = np.abs(np.diff(v, axis=1)).sum(2)
        cost = np.minimum(step[:, :-1], step[:, 1:]).sum(0)
        ends = np.linspace(0, n, change + 1).round().astype(int)
        times = np.ones(n, int)
        for lo, hi in zip(ends[:-1], ends[1:]): times[lo + int(np.argmin(cost[lo:hi]))] += 1 if factor > 1 else -1
        b = np.repeat(b, times, axis=1)
        a = b if axis == 1 else b.transpose(1, 0, 2)
    return a


def true_size(a, pitch, scale):
    factor = pitch / scale
    return a if abs(factor - 1) <= CLOSE else resize(a, factor)


def front_corner(a):
    """The front corner of a building's footprint: where its two lower outline edges, both at the 2:1 slope, meet. Each
    edge is the lowest line that at least a seventh of its columns lie on, so ladder feet and door recesses do not
    count."""
    solid = a[..., 3] > 0
    xs = np.nonzero(solid.any(0))[0]
    low = np.array([np.nonzero(solid[:, x])[0][-1] for x in xs])
    mid = xs[int(np.argmax(np.convolve(low, np.ones(5) / 5, 'same')))]

    def edge(side, slope):
        at = np.floor(low[side] - slope * xs[side]).astype(int)
        lines, count = np.unique(at, return_counts=True)
        two = count + np.append(np.where(np.diff(lines) == 1, count[1:], 0), 0)  # a 2:1 stair spans two half steps
        return lines[two >= max(3, side.sum() / 7)][-1]

    left, right = edge(xs < mid - 2, 0.5), edge(xs > mid + 2, -0.5)
    return int(right - left), min(a.shape[0] - 1, int((left + right + 1) // 2))


# ---- a lower house ----

# The slate house was drawn with two storeys on a footprint of one cell: 9.5 m tall and 5.6 m wide, it looked like a tower
# among the cottages (owner, 2026-12-22). The band between these heights above the ground (texels), its upper storey, is
# taken out, which leaves a cottage as tall as the thatched one.
STOREY = {'house_slate': (84, 161)}


def without_storey(a, corner, low, high):
    """The building without what lies between two heights above the ground; everything above comes down onto the rest."""
    ax, ay = corner
    k = high - low
    out = np.zeros_like(a)
    for x in range(a.shape[1]):
        # The walls' foot rises 1 in 2 to both sides of the front corner. A texel lower on the door wall and higher on the
        # gable wall, the cut misses the line under the eave and the brace under the gable beam.
        cut = ay - abs(x - ax) // 2 - low + 1 + (x > ax) - (x < ax)
        out[cut:, x] = a[cut:, x]
        out[k:cut, x] = a[:cut - k, x]
    return out[k:]


# ---- the cottage of picture 39 ----

def cottage_39(src):
    """The thatched cottage of picture 39 on its own 270 x 480 grid, without the villager. His head covers the lowest
    stones of 12 columns of the door wall and darkens 2 columns beside it; they are filled with the wall 12 columns
    further right, 6 rows up (the wall's 2:1 line)."""
    im = load(src, THATCH_39)
    (box, _), = subjects(im)
    a = whole(key(decode(im, box, 2.8)[0], reds=False))
    hair = dict(zip(range(175, 187), (209, 208, 207, 206, 206, 206, 206, 206, 206, 207, 208, 209)))  # its outline
    if any(a[y, x, :3].max() > 60 for x, y in hair.items()): raise ValueError('picture 39: the villager is not where he was')
    for x in range(186, 172, -1):  # from the right, so that the wall copied is always whole
        y = hair.get(x, 209)
        a[y:, x] = a[y - 6:-6, x + 12]
    for x in range(160, a.shape[1]): a[max(0, 207 - (x - 190) // 2):, x, 3] = 0  # below the wall's foot: the rest of him
    a = whole(a)
    return a if THATCH_SIZE == 1 else resize(a, THATCH_SIZE)


# ---- the fence ----

def longer_rails(a, lo, hi, n):
    """Makes the rails between columns lo and hi n columns longer: n columns are repeated n across and n/2 down, along the
    rails' own 2:1 line, where the repeat fits the drawing best. Everything further right moves along."""
    h, w = a.shape[:2]
    down = np.zeros_like(a)
    down[n // 2:] = a[:h - n // 2]
    fit = {m: np.abs(down[:, m - n].astype(int) - a[:, m]).sum() + np.abs(down[:, m - n - 1].astype(int) - a[:, m - 1]).sum()
           for m in range(lo + n + 1, hi)}
    m = min(fit, key=fit.get)
    return np.hstack([a[:, :m], down[:, m - n:]])


def fence(src):
    """One piece for one cell edge (102 across, 51 down): posts on both ends and in the middle. The end posts have the
    same outline and stand exactly on the edge's ends, so the next piece's post covers this one's. The picture's bays are
    44 x 22; the rails are made longer to reach 50 x 25 and 52 x 26. Drawn running down-right, mirrored at the end."""
    im = load(src, '50-fence-204-cell')
    things = subjects(im)
    a = whole(key(decode(alone(im, things, 0), things[0][0], 8.5)[0]))
    if a.shape[:2] != (104, 142): raise ValueError('picture 50: the posts are not where they were')
    first = a[:37, :10]
    last = np.vstack([a[66:86, 132:], a[87:, 132:]])         # no rails leave the last post; it is one row taller
    last = np.where(last[..., 3:] > 0, last, first)
    last[..., 3] = first[..., 3]                             # exactly the first post's outline
    a = np.vstack([a, np.zeros((12, 142, 4), np.uint8)])
    a = longer_rails(a, 54, 88, 8)
    a = longer_rails(a, 10, 44, 6)[:88, :112].copy()
    a[:, 102:] = 0
    a[51:, 102:] = last
    return a[:, ::-1].copy(), (56, 60)   # 60: the posts' feet are a few rows deep, their middle stands on the edge


# ---- all of it ----

def build(src):
    src = Path(src)
    out = {}
    for name, (stem, pitch) in BUILDINGS.items():
        if name in LATER and not (src / f'{stem}.png').exists():
            if name == 'house_thatch':
                a = cottage_39(src)
                out[name] = (a, front_corner(a), 'building')
            continue
        im = load(src, stem)
        things = subjects(im)
        i = max(range(len(things) - 1), key=lambda j: things[j][1].sum())
        rgb, drawn = decode(alone(im, things, i), things[i][0], pitch or im.shape[1] / 180)
        a = true_size(whole(key(rgb)), drawn, villager_scale(im, things[-1][0]))
        out[name] = (a, FRONT.get(name) or front_corner(a), 'building')
    for stem, wanted in SCENERY.items():
        im = load(src, stem)
        things = subjects(im)
        for name, i, pitch, (x, up) in wanted:
            rgb, drawn = decode(alone(im, things, i), things[i][0], pitch)
            cut = close_specks(whole(key(rgb)))
            a = true_size(cut, drawn, villager_scale(im, things[-1][0]))
            h, w = a.shape[:2]
            out[name] = (a, (round((x + .5) * w / cut.shape[1]), h - 1 - round(up * h / cut.shape[0])), 'prop')
    a, anchor = fence(src)
    out['fence'] = (a, anchor, 'prop')
    for name, band in STOREY.items():
        a, corner, kind = out[name]
        a = without_storey(a, corner, *band)
        out[name] = (a, front_corner(a), kind)
    return out
