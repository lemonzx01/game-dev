"""True-size cut of everything that lies on the ground: people asleep and dead (13-lying, 18-children row 5), carcasses
(14-carcasses) and ruined buildings (15-ruins). One texel is 1/34 m of height: a standing person is 58 texels, a cell
204 x 102.

These sheets have no reference villager and are drawn with small pixels (about 2 image px each), so one texel covers
several image px. The scale of each sprite is image px per texel (the grid is image size / that number). Two steps differ
from the other modules, because theirs lose detail here:
- clean() removes the magenta at full image size and only in the rim. A repair inside the art too would put dark specks
  into red skin, belts and roof timber.
- shrink() gives a texel the colour of the larger of its two colour groups (dark line or light surface), not a blend of
  both, so the thin drawn outlines stay lines when two or more drawn pixels fall on one texel.
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

import iso_common as iso

MAGENTA = np.array([255.0, 0, 255.0])
INK = np.array([34.0, 22.0, 14.0])  # the dark brown outline of these sheets
LUMA = np.array([0.3, 0.59, 0.11])

# name: (image px per texel, box x0 y0 x1 y1 in the image, anchor x y in the image)
# People: 4.3 (grid 238 x 133) is exactly 2 drawn pixels per texel and gives the true length: 1.7 m along the ground
# diagonal is 53 texels at the scale of the standing people, and the head is the villager's. Anchor: the middle of the bedroll or of the body, gear not counted.
PEOPLE = {
    'human_sleep': (1024 / 238, (10, 0, 312, 174), (162, 90)),
    'guard_sleep': (1024 / 238, (10, 172, 332, 345), (163, 262)),
    'demon_sleep': (1024 / 238, (10, 344, 312, 526), (164, 436)),
    'human_dead': (1024 / 238, (740, 0, 1012, 162), (882, 84)),
    'guard_dead': (1024 / 238, (710, 166, 1014, 340), (847, 254)),
    'demon_dead': (1024 / 238, (720, 354, 1024, 560), (872, 452)),
}
# Children: curled up at 4 (grid 336 x 189) they are as long as the true-size curled child of sheet 23 (39 to 40 texels).
# On the bedroll 4 would make the child 0.83 of an adult's length; 4.4 gives 0.74, the ratio of the standing pair.
CHILDREN = {
    'child_sleep': (4.4, (36, 604, 300, 756), (168, 681)),
    'child_dead': (4.0, (412, 630, 592, 736), (503, 684)),
    'demonchild_sleep': (4.4, (708, 604, 972, 756), (840, 681)),
    'demonchild_dead': (4.0, (1086, 630, 1266, 746), (1174, 684)),
}
# Carcasses: scales matched to the living animals of sheets 08, 09 and 22 by head and trunk.
CARCASSES = {
    'deer_dead': (6.0, (10, 130, 440, 344), (225, 238)),
    'deer_eaten': (6.0, (458, 130, 888, 344), (672, 238)),
    'deer_bones': (6.0, (906, 130, 1334, 344), (1120, 238)),
    'rabbit_dead': (12.0, (84, 504, 364, 650), (224, 580)),
    'rabbit_bones': (12.0, (548, 512, 804, 650), (677, 584)),
    'sheep_dead': (8.0, (930, 456, 1308, 682), (1119, 572)),
}
# Ruins: at 2 one texel is one drawn pixel and a house fills its cell. The storehouse is drawn wider and needs 2.14 to
# fit; the well and the stall are small things drawn large. Anchor: the front corner of the footprint; for the two
# L-shaped houses it is where the lines of the two front walls meet, a little below the lowest wall.
RUINS = {
    'ruin_thatch': (2.0, (30, 14, 430, 362), (204, 348)),
    'ruin_slate': (2.0, (470, 0, 860, 372), (645, 365)),
    'ruin_tile': (2.0, (900, 2, 1330, 362), (1121, 377)),
    'ruin_store': (2.14, (0, 388, 450, 746), (236, 750)),
    'ruin_well': (4.0, (520, 484, 830, 692), (672, 658)),
    'ruin_stall': (2.7, (980, 420, 1262, 716), (1087, 704)),
}
# sheet: (cuts, kind, ink). ink: the share of dark pixels at which a texel takes the dark colour (see shrink)
SHEETS = {'13-lying': (PEOPLE, 'lying', 0.4), '18-children': (CHILDREN, 'lying', 0.4),
          '14-carcasses': (CARCASSES, 'lying', 0.5), '15-ruins': (RUINS, 'building', 0.4)}
# Bones are thin and pale: they keep their own colour rather than their outline's. (ink, cover)
BONES = {'deer_bones': (0.6, 0.5), 'rabbit_bones': (0.75, 0.4)}


def spread(mask, r):
    """The mask grown by r px in every direction."""
    for axis in (0, 1):
        grown = mask.copy()
        for d in range(1, r + 1):
            m, g = np.moveaxis(mask, axis, 0), np.moveaxis(grown, axis, 0)
            g[d:] |= m[:-d]
            g[:-d] |= m[d:]
        mask = grown
    return mask


def clean(rgb, pinks=False, rim=4, reach=7):
    """Keys out the magenta and the darker magenta shadows on the ground, then takes the magenta out of the rim. A
    tinted rim pixel is a mix of outline, magenta and an art colour close by; that colour is the clean neighbour which
    explains the pixel best. Without one, equal red and blue are taken away. Untinted pixels stay.
    `pinks`: the art itself has no pink or red skin, so any pink pixel is tinted, however far from the rim."""
    f = rgb.astype(float)
    r, g, b = f[..., 0], f[..., 1], f[..., 2]
    tint = np.minimum(r, b) - g
    back = tint > 140  # more than half magenta, as the shadows (200, 5, 195) are; tinted twigs and outlines stay
    solid = ~back
    pink = (tint > 5) | (r > g + 25) & (b > 0.88 * g) & (r < 1.85 * g) if pinks else tint > 20
    todo = solid & (pink |
                    spread(back, rim) & ((tint > 3) | (b > 0.78 * g) & (r > g + 10)))
    ys, xs = np.nonzero(todo)
    seen = f[ys, xs]
    r, g, b = seen.T
    # no neighbour fits: warm colours have less blue than green, grey and blue ones and red skin about as much
    warm = (r > b + 5) & ((r < 110) | (r < 1.85 * g) | (b > g + 30))
    share = (np.where(warm, np.minimum(b - 0.72 * g, r - g - 8), b - g) / 255).clip(0, 0.6)  # of magenta
    colour = (seen - share[:, None] * MAGENTA) / (1 - share)[:, None]
    best = np.full(len(ys), 22.0)  # a worse fit than this is no explanation
    fit = np.pad(solid & ~todo, reach)
    near = np.pad(f, ((reach, reach), (reach, reach), (0, 0)))
    v, w = MAGENTA - INK, seen - INK
    for dy in range(-reach, reach + 1, 2):
        for dx in range(-reach, reach + 1, 2):
            at = ys + reach + dy, xs + reach + dx
            u = near[at] - INK
            uu, uv, wu, vv, wv = (u * u).sum(1) + 1, u @ v, (w * u).sum(1), v @ v, w @ v
            art = np.clip((wu * vv - wv * uv) / np.maximum(uu * vv - uv * uv, 1), 0, 1.1)
            mag = np.clip((wv - art * uv) / vv, 0, 1)
            off = np.linalg.norm(w - art[:, None] * u - mag[:, None] * v, axis=1) + 0.35 * (abs(dy) + abs(dx))
            take = fit[at] & (off < best)
            best[take], share[take] = off[take], mag[take]
            colour[take] = (INK + (art / np.maximum(1 - mag, 0.2))[:, None] * u)[take]
    out = np.dstack([rgb, np.where(solid, 255, 0)]).astype(np.uint8)
    out[ys, xs, :3] = np.clip(colour, 0, 255)
    out[ys[share > 0.55], xs[share > 0.55], 3] = 0
    return out


def shrink(a, k, ink=0.4, cover=0.5):
    """One texel per k x k image px. It is opaque when `cover` of it is; its colour is the mean of the dark or of the
    light half of its pixels: the dark half when that is at least `ink` of them."""
    h, w = a.shape[:2]
    gh, gw = int(np.ceil(h / k)), int(np.ceil(w / k))
    row, col = np.minimum((np.arange(h) + 0.5) / k, gh - 1).astype(int), np.minimum((np.arange(w) + 0.5) / k, gw - 1).astype(int)
    texel = row[:, None] * gw + col[None]
    size = np.bincount(texel.ravel(), minlength=gh * gw)
    solid = a[..., 3] > 0
    at, c = texel[solid], a[solid][:, :3].astype(float)
    light = c @ LUMA
    total = lambda weight: np.bincount(at, weight, gh * gw)
    n = total(np.ones(len(at)))
    lo, hi = np.full(gh * gw, 255.0), np.zeros(gh * gw)
    np.minimum.at(lo, at, light)
    np.maximum.at(hi, at, light)
    split, everything = (lo + hi) / 2, total(light)
    for _ in range(4):  # two-means on brightness
        dark = light <= split[at]
        nd, sd = total(dark.astype(float)), total(light * dark)
        split = np.where((nd > 0) & (nd < n), (sd / np.maximum(nd, 1) + (everything - sd) / np.maximum(n - nd, 1)) / 2, split)
    dark = light <= split[at]
    want_dark = total(dark.astype(float)) >= ink * n
    use = ((hi - lo < 30)[at] | (dark == want_dark[at])).astype(float)
    out = np.zeros((gh * gw, 4), np.uint8)
    count = np.maximum(total(use), 1)
    for i in range(3): out[:, i] = np.clip(total(c[:, i] * use) / count, 0, 255)
    out[(n > 0) & (n >= cover * size), 3] = 255
    out[out[:, 3] == 0] = 0
    return out.reshape(gh, gw, 4)


def despeck(a, least):
    """Drops loose bits smaller than `least` texels."""
    for bit in iso.blobs(a[..., 3] > 0):
        if len(bit) < least: a[tuple(np.transpose(bit))] = 0
    return a


def without_helmet(rgb):
    """The sleeping guard wears his helmet and has a second one beside the bed, which reads as a mistake: left out."""
    rgb = rgb.copy()
    y, x = np.mgrid[:rgb.shape[0], :rgb.shape[1]]
    grey = rgb[..., 2].astype(int) >= rgb[..., 0].astype(int) - 12
    edge = 246 + (x - 25) * 0.5  # the bedroll's lower edge
    rgb[(x > 34) & (x < 90) & (y < 316) & ((y > edge + 3) | (y > edge - 4) & grey)] = MAGENTA
    return rgb


def without_antlers(rgb):
    """The living deer has no antlers (09-deer), the three dead ones of this sheet do. They stand clear of the head."""
    im = Image.fromarray(rgb)
    for dx in (0, 448, 896):
        ImageDraw.Draw(im).polygon([(x + dx, y) for x, y in ((2, 190), (2, 251), (62, 251), (72, 243), (78, 240), (92, 231),
                                    (100, 218), (108, 190), (108, 150), (60, 150))], fill=tuple(int(v) for v in MAGENTA))
    return np.asarray(im)


def build(src: Path):
    sprites = {}
    for sheet, (cuts, kind, ink) in SHEETS.items():
        image = np.asarray(Image.open(Path(src) / f'{sheet}.png').convert('RGB'))
        if sheet == '13-lying': image = without_helmet(image)
        if sheet == '14-carcasses': image = without_antlers(image)
        for name, (k, (x0, y0, x1, y1), (ax, ay)) in cuts.items():
            # the ruins stand on dirt that is mixed with magenta, and magenta shows between the ribs
            a = clean(image[y0:y1, x0:x1], pinks=kind == 'building' or name in BONES)
            a = shrink(a, k, *BONES.get(name, (ink, 0.5)))
            a = despeck(a, 2 if name in BONES else 6)
            ys, xs = np.nonzero(a[..., 3])
            top, left = ys.min(), xs.min()
            sprites[name] = (a[top:ys.max() + 1, left:xs.max() + 1],
                             (int(round((ax - x0) / k)) - int(left), int(round((ay - y0) / k)) - int(top)), kind)
    return sprites
