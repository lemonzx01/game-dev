"""Trim the faint baked glow from pixelfx sprite sheets so they sit on the daylight isometric map.

pixelfx bakes its additive light into the sheet as colour with low alpha. Over grass in daylight that wide, faint
halo reads as a grey box round the effect. Pixels below MIN_ALPHA are made fully transparent; everything else
(the pixel-art shapes, translucent smoke and the bright core of the glow) is kept as exported.

    python tools/art/trim_fx_glow.py Game/Assets/Effects/fireball.png [more.png ...]
"""
import sys

import numpy as np
from PIL import Image

MIN_ALPHA = 40


def trim(path: str) -> None:
    a = np.array(Image.open(path).convert("RGBA"))
    faint = a[..., 3] < MIN_ALPHA
    before = int((a[..., 3] > 0).sum())
    a[faint] = 0
    Image.fromarray(a, "RGBA").save(path, optimize=True)
    print(f"{path}: {before} -> {int((a[..., 3] > 0).sum())} visible pixels")


if __name__ == "__main__":
    for p in sys.argv[1:]:
        trim(p)
