"""Imports the card animation effects batch from ~/Downloads/gunvolt_copen/sprites:
- Flashfield's bubble: the first three sprites of gunvolt_effects_sprite_sheet.png (quarter discs whose centre is
  their bottom-right corner) -> images/fx/flashfield_(1|2|3).png, each mirrored into a whole disc
- explosions from gv_effects.png -> images/fx/explosion_small.png (Photon Detonator) and explosion_big.png
  (Doomsday Charge), horizontal strips of same-size cells, centred

    python3 tools/import_batch6.py
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(__file__))
from import_batch2 import SRC, out, strip  # noqa: E402
from sheet_frames import frames  # noqa: E402

GV_SHEET = os.path.join(SRC, "sprites", "gunvolt_effects_sprite_sheet.png")
GV_EFFECTS = os.path.join(SRC, "sprites", "gv_effects.png")

# Top-left corners of the three quarter discs (their components are picked by the pixel there)
ARCS = [(11, 11, 330, 330), (331, 1, 620, 290), (620, 1, 910, 291)]


def import_flashfield():
    img = Image.open(GV_SHEET).convert("RGBA")
    rgba = np.array(img)
    labels, _ = ndimage.label(rgba[:, :, 3] > 8)
    for i, (x0, y0, x1, y1) in enumerate(ARCS, start=1):
        region = labels[y0:y1, x0:x1]
        ids, counts = np.unique(region[region > 0], return_counts=True)
        keep = ids[np.argmax(counts)]
        quarter = rgba[y0:y1, x0:x1].copy()
        quarter[region != keep] = 0
        q = Image.fromarray(quarter)
        q = q.crop(q.getbbox())
        # The disc's centre is the quarter's bottom-right corner: a square of the larger side
        side = max(q.width, q.height)
        square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
        square.paste(q, (side - q.width, side - q.height))
        disc = Image.new("RGBA", (side * 2, side * 2), (0, 0, 0, 0))
        disc.paste(square, (0, 0))
        disc.paste(square.transpose(Image.FLIP_LEFT_RIGHT), (side, 0))
        disc.paste(square.transpose(Image.FLIP_TOP_BOTTOM), (0, side))
        disc.paste(square.transpose(Image.ROTATE_180), (side, side))
        # Halved: plenty for a bubble around one character
        disc = disc.resize((side, side), Image.LANCZOS)
        disc.save(out("fx", f"flashfield_{i}.png"))
        print(f"Flashfield {i}: {disc.width}x{disc.height}")


def import_explosions():
    img, fs = frames(GV_EFFECTS, 2)
    boxes = {(r, f): box for r, f, box in fs}
    for name, picks in {
        "explosion_small": [(3, f) for f in range(12, 21)],
        "explosion_big": [(3, f) for f in range(64, 70)],
    }.items():
        cells = [img.crop(boxes[p]) for p in picks]
        sheet, (cw, ch) = strip(cells, anchor="center", vertical=False)
        sheet.save(out("fx", name + ".png"))
        print(f"FX {name}: {cw}x{ch}, {len(cells)} frames")


if __name__ == "__main__":
    import_flashfield()
    import_explosions()
