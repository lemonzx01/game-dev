"""Autumn and winter looks at true size (one texel = 1/34 m, a person 58 texels tall).

Autumn: the summer oaks and the berry bush with their leaf tones mapped, by lightness, onto the leaf tones of
        17-autumn.png. Trunk, twigs, outline, size and anchor stay as they are in summer.
Winter: pines   - the light needle tones on the upper side of each clump become the snow tones of 16-winter.png;
        oaks    - the bare trees of 16-winter.png sampled at the summer oaks' heights, their bark in the summer oak's tones;
        sapling - its few leaves turn dry brown and stay on, as they do on real young oaks;
        berry   - the bare bush of 16-winter.png at 1.4 m.
Only colours change on the summer sprites, so autumn() and snow() can be given any cut of them.

build(src, summer sprites) -> {name: (rgba, (anchor x, anchor y), kind)}
"""
from pathlib import Path

import numpy as np
from PIL import Image

import iso_common as iso

LUM = np.array([.30, .59, .11])

# Bare plants of 16-winter.png: box in image px, height in image px. A tree gets
# its summer height, the bush 1.4 m.
BARE = {
    'oak_1_winter': ((634, 120, 842, 424), 294),
    'oak_2_winter': ((322, 44, 582, 424), 372),
    'oak_3_winter': ((322, 44, 582, 424), 372),
    'berry_winter': ((285, 525, 508, 718), 176),
}

# Tone ramps: lightness levels and the colour each becomes; tones in between are blended along the ramp.
OAK_LEAF = [4, 29, 40, 94, 125, 190]   # the oaks' own tones: black rim, two shades, leaf, half light, light
BUSH_LEAF = [4, 42, 48, 70, 91, 126]   # the berry bush's
LEAVES = {  # leaf tones measured on the crowns and the bush of 17-autumn.png, dark to light
    'orange': [(0, 0, 0), (129, 35, 12), (151, 51, 18), (215, 114, 26), (230, 140, 36), (251, 181, 62)],
    'red': [(0, 0, 0), (56, 5, 8), (100, 14, 20), (158, 40, 41), (190, 63, 48), (237, 118, 61)],
    'yellow': [(0, 0, 0), (104, 42, 8), (145, 74, 19), (214, 134, 30), (231, 155, 40), (253, 195, 63)],
    'brown': [(0, 0, 0), (82, 39, 35), (112, 40, 31), (151, 66, 34), (185, 101, 62), (210, 125, 80)],
    'bush': [(0, 0, 0), (54, 8, 8), (67, 14, 12), (118, 35, 26), (150, 60, 37), (192, 99, 50)],
}
SNOW_TONES = [(153, 183, 210), (177, 204, 225), (205, 224, 233), (225, 236, 242)]  # 16-winter.png
NEEDLE_SNOW = [48, 70, 90, 110], SNOW_TONES       # needle lightness -> snow
SNOW = [175, 198, 220, 233], SNOW_TONES           # snow drawn on 16 -> the same tones, without their magenta tint
BARK = [0, 20, 40, 54, 86, 96], [(0, 0, 0), (23, 14, 10), (53, 36, 27), (71, 50, 36), (110, 80, 55), (124, 91, 63)]  # oak 31


def picture(src, sheet):
    return np.asarray(Image.open(Path(src) / f'{sheet}.png').convert('RGB'))


def light(a):
    return a[..., :3].astype(float) @ LUM


def paint(a, mask, level, ramp):
    """Colours the masked texels of a by their lightness level along a tone ramp (levels, colours)."""
    levels, tones = ramp
    for i in range(3):
        a[..., i][mask] = np.round(np.interp(level[mask], levels, [t[i] for t in tones]))


def around(mask):
    """The mask grown by one texel to all sides."""
    p = np.pad(mask, 1)
    return np.logical_or.reduce([p[1 + dy:p.shape[0] - 1 + dy, 1 + dx:p.shape[1] - 1 + dx]
                                 for dy in (-1, 0, 1) for dx in (-1, 0, 1)])


def foliage(a):
    """Leaf and needle texels: green or yellow-green, and beside them the dark rim where magenta still tints it (blue
    above green). Wood is redder than that."""
    r, g, b = (a[..., i].astype(int) for i in range(3))
    solid = a[..., 3] > 0
    green = solid & (((g > r + 1) & (g >= b - 25)) | ((g > r - 12) & (g > b + 35)))
    return green | (solid & (b > g) & (light(a) < 70) & around(green & (light(a) > 24)))


def autumn(a, tones, levels=OAK_LEAF):
    out = a.copy()
    paint(out, foliage(a), light(a), (levels, LEAVES[tones]))
    return out


def snow(a, share=.75, clump=55):
    """Snow on a conifer: a clump is where the needles are light on average (3 x 5 texels); in every column the upper
    `share` of a clump turns its light needle tones into snow. Specks (under a twelfth of the tree's width) stay needles."""
    level, needles = light(a), foliage(a)
    total, count = np.zeros(level.shape), np.zeros(level.shape)
    for dy in (-1, 0, 1):
        for dx in (-2, -1, 0, 1, 2):
            near = np.roll(needles, (dy, dx), (0, 1))
            total += np.where(near, np.roll(level, (dy, dx), (0, 1)), 0)
            count += near
    inside = needles & (total >= clump * np.maximum(count, 1))
    white = np.zeros_like(needles)
    for x in range(a.shape[1]):
        ys = np.nonzero(inside[:, x])[0]
        for run in np.split(ys, np.nonzero(np.diff(ys) > 1)[0] + 1):
            white[run[:max(2, round(len(run) * share))], x] = len(run) > 0
    white &= inside & (level >= NEEDLE_SNOW[0][0])
    for patch in iso.blobs(white):
        if len(patch) < a.shape[1] // 12:
            for y, x in patch: white[y, x] = False
    out = a.copy()
    paint(out, white, level, NEEDLE_SNOW)
    return out


def sample(im, box, k):
    """What iso.native does, for one box of a picture at k image px per texel: the middle of each texel's block."""
    x0, y0, x1, y1 = box
    gw, gh = round((x1 - x0) / k), round((y1 - y0) / k)
    px, py = (x1 - x0) / gw, (y1 - y0) / gh
    out = np.zeros((gh, gw, 3), np.uint8)
    for j in range(gh):
        ya = y0 + int((j + .25) * py)
        yb = max(y0 + int((j + .75) * py), ya + 1)
        for i in range(gw):
            xa = x0 + int((i + .25) * px)
            block = im[ya:yb, xa:max(x0 + int((i + .75) * px), xa + 1)].reshape(-1, 3)
            out[j, i] = block[0] if len(block) == 1 else np.median(block, axis=0)
    return out


def bare(rgb):
    """Keys a leafless plant. Its twigs are one drawn pixel thin, so all of them are part magenta: the share of magenta
    (red and blue above green) decides what is background, is taken out, and the wood and snow tones are then read by
    lightness. Borrowing the colour of a neighbour instead leaves dark dots on the trunk."""
    f = rgb.astype(float)
    share = np.clip((np.minimum(f[..., 0], f[..., 2]) - f[..., 1]) / 255, 0, .95)
    a = np.dstack([np.clip((f - share[..., None] * [255, 0, 255]) / (1 - share)[..., None], 0, 255),
                   np.where(share < .5, 255, 0)]).astype(np.uint8)
    level, solid = light(a), a[..., 3] > 0
    white = solid & ((level > 150) | ((level > 95) & (a[..., 2] > a[..., 0].astype(int) + 5)))
    paint(a, white, level, SNOW)
    paint(a, solid & ~white, level, BARK)
    # what is left of the blend outside the dark outline is no part of the plant: light specks beside a dark texel
    level = light(a)
    dark = np.pad(solid & (level < 25), 1)
    beside = dark[:-2, 1:-1] | dark[2:, 1:-1] | dark[1:-1, :-2] | dark[1:-1, 2:]
    solid &= ~(~white & (share > .2) & (level > 45) & beside)
    a[..., 3] = np.where(solid, 255, 0)
    return iso.cut(a, max(iso.blobs(solid), key=len))


def foot(a):
    """The middle of a plant's base: the middle of its foot, a quarter of the foot's width above the lowest texel (a
    circle on the ground is half as deep as wide). The foot is the lowest tenth of the plant."""
    xs = np.nonzero(a[-max(3, a.shape[0] // 10):, :, 3].any(0))[0]
    width = xs[-1] - xs[0] + 1
    return int(xs[0] + xs[-1] + 1) // 2, a.shape[0] - 1 - round(width / 4)


def build(src, plants):
    """plants: the summer sprites of iso_buildings, name -> (rgba, anchor, kind)."""
    out = {}
    for n in range(4):
        s, anchor = plants[f'oak_{n}'][:2]
        for tones in ('orange', 'red', 'yellow'): out[f'oak_{n}_autumn_{tones}'] = (autumn(s, tones), anchor, 'prop')
        s, anchor = plants[f'pine_{n}'][:2]
        out[f'pine_{n}_winter'] = (snow(s), anchor, 'prop')
    s, anchor = plants['oak_0'][:2]
    out['oak_0_winter'] = (autumn(s, 'brown'), anchor, 'prop')
    s, anchor = plants['berry_bare'][:2]
    out['berry_autumn'] = (autumn(s, 'bush', BUSH_LEAF), anchor, 'prop')
    im = picture(src, '16-winter')
    for name, (box, high) in BARE.items():
        tree = name.removesuffix('_winter')
        texels = plants[tree][0].shape[0] if tree in plants else 48
        s = bare(sample(im, box, high / texels))
        out[name] = (s, foot(s), 'prop')
    return out
