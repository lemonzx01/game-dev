"""What the parts of the isometric importer (import_iso_art.py) share: reading a sheet on its art-pixel grid, keying out the
magenta background and separating the drawn things. Deterministic, Pillow + NumPy only.
"""
from collections import deque

import numpy as np
from PIL import Image


def native(path, grid):
    """A sheet on its own grid of (columns, rows) art pixels: the median of the middle of each one."""
    im = np.asarray(Image.open(path).convert('RGB')).astype(int)
    h, w = im.shape[:2]
    gw, gh = grid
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


def cut(a, pts):
    """The given (y, x) points alone, trimmed to their box."""
    keep = np.zeros(a.shape[:2], bool)
    for y, x in pts: keep[y, x] = True
    sub = a.copy()
    sub[~keep, 3] = 0
    return trim(sub)


def diamond_mask(w, h):
    yy, xx = np.mgrid[0:h, 0:w]
    return (np.abs(xx + 0.5 - w / 2) / (w / 2) + np.abs(yy + 0.5 - h / 2) / (h / 2)) <= 1.0
