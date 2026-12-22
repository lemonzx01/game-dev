"""Cuts the isometric art (Assets/Source/iso-art-2026-12-08/*.png) into one game atlas at true size.

One atlas pixel is one art pixel, 1/34 m: a person is 58 tall and a map cell (6 m) is a 204 x 102 diamond. The renderer
draws each at 64/204 of a world pixel (Iso.ArtPixel). The owner's rule is to keep the art as it was drawn: no outlines or
marks are added, and a sheet is only resampled where it was drawn at another size than the 58 px villager's.
The parts, one module each, know their sheets: iso_creatures, iso_lying, iso_buildings, iso_ground, iso_seasons.

Output in Game/Assets/Art/iso: iso_atlas.png and iso_atlas.json (name -> region and anchor, the pixel placed on the world
point: the middle between a creature's feet, the middle of something lying, a building's front corner, the foot of a tree), and
iso_ground.png, the SURFACES one below the other, each a picture that repeats in x and y.
Deterministic, Pillow + NumPy only. Run: python tools/art/import_iso_art.py [preview folder]
"""
import json
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

import iso_buildings
import iso_creatures
import iso_ground
import iso_lying
import iso_seasons

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'Assets/Source/iso-art-2026-12-08'
OUT = ROOT / 'Game/Assets/Art/iso'
PARTS = [iso_buildings, iso_creatures, iso_ground, iso_lying]
SURFACES = ['ground_grass', 'ground_forest', 'ground_rock', 'ground_snow', 'ground_shallow', 'ground_deep', 'ground_farmland']  # terrain.gdshader
WIDTH = 2048
GAP = 8  # px between sprites: down to mipmap 3 no texel mixes two neighbours, at 4, for the widest zoom, a few at the edge do


def build():
    with ProcessPoolExecutor(len(PARTS)) as pool:
        parts = [job.result() for job in [pool.submit(part.build, SRC) for part in PARTS]]
    parts.append(iso_seasons.build(SRC, parts[0]))  # the summer trees and bushes in the other seasons' colours
    sprites = {}
    for part in parts:
        twice = sprites.keys() & part.keys()
        if twice: raise ValueError(f'two parts make {sorted(twice)}')
        sprites.update(part)
    return sprites


def clean_edges(a):
    """Gives transparent pixels the sprite's mean colour. They still hold the magenta background, which would show as a
    pink rim wherever pixels are averaged (Godot itself only repairs the few next to the edge)."""
    a = a.copy()
    solid = a[..., 3] > 0
    a[~solid, :3] = a[solid, :3].mean(0).astype(np.uint8)
    return a


def pack(sprites):
    x = y = row = GAP
    places = {}
    for name, (s, _, _) in sorted(sprites.items(), key=lambda kv: (-kv[1][0].shape[0], kv[0])):
        h, w = s.shape[:2]
        if x + w + GAP > WIDTH: x, y, row = GAP, y + row + GAP, 0
        places[name] = (x, y)
        x += w + GAP
        row = max(row, h)
    atlas = np.zeros((y + row + GAP, WIDTH, 4), np.uint8)
    meta = {}
    for name in sorted(sprites):
        s, (ax, ay), kind = sprites[name]
        px, py = places[name]
        h, w = s.shape[:2]
        atlas[py:py + h, px:px + w] = clean_edges(s)
        meta[name] = {'x': px, 'y': py, 'w': w, 'h': h, 'ax': int(ax), 'ay': int(ay), 'kind': kind}
    return atlas, meta


def preview(sprites, folder):
    """Contact sheets by kind, for looking the result over: every sprite with its name and size, standing on its anchor."""
    folder.mkdir(parents=True, exist_ok=True)
    for kind in sorted({k for _, _, k in sprites.values()}):
        x = y = 4
        row, at = 0, []
        for name in sorted(n for n, s in sprites.items() if s[2] == kind):
            h, w = sprites[name][0].shape[:2]
            if x + max(w, 90) > 1800: x, y, row = 4, y + row + 18, 0
            at.append((name, x, y))
            x += max(w, 90) + 6
            row = max(row, h)
        sheet = Image.new('RGBA', (1800, y + row + 20), (92, 112, 56, 255))
        draw = ImageDraw.Draw(sheet)
        for name, x, y in at:
            s, (ax, ay), _ = sprites[name]
            sheet.alpha_composite(Image.fromarray(s, 'RGBA'), (x, y + 12))
            draw.text((x, y), f'{name} {s.shape[1]}x{s.shape[0]}', fill='white')
            draw.point((x + ax, y + 12 + ay), fill='red')
        sheet.save(folder / f'{kind}.png')


def main():
    sprites = build()
    OUT.mkdir(parents=True, exist_ok=True)
    ground = [sprites.pop(name)[0] for name in SURFACES]
    Image.fromarray(np.vstack(ground), 'RGBA').save(OUT / 'iso_ground.png')
    atlas, meta = pack(sprites)
    Image.fromarray(atlas, 'RGBA').save(OUT / 'iso_atlas.png')
    (OUT / 'iso_atlas.json').write_text(json.dumps({'shadows': iso_creatures.shadows(sprites), 'sprites': meta}, indent=1) + '\n', encoding='utf-8', newline='\n')
    print(f'{len(meta)} sprites, atlas {atlas.shape[1]}x{atlas.shape[0]}')
    if len(sys.argv) > 1: preview(sprites, Path(sys.argv[1]))


if __name__ == '__main__':
    main()
