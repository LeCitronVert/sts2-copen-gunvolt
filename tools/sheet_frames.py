"""Splits an irregular sprite sheet into frames: rows separated by fully transparent lines, then frames inside each
row separated by fully transparent columns (gaps narrower than --merge pixels are bridged).

    python3 tools/sheet_frames.py sheet.png [--merge 3]

Prints one line per frame: row index, frame index, and its box (x0 y0 x1 y1).
"""
import sys

from PIL import Image


def _runs(mask, merge):
    """[start, end) runs of True in mask, bridging gaps shorter than merge."""
    runs = []
    start = None
    for i, v in enumerate(mask):
        if v and start is None:
            start = i
        elif not v and start is not None:
            runs.append([start, i])
            start = None
    if start is not None:
        runs.append([start, len(mask)])
    merged = []
    for r in runs:
        if merged and r[0] - merged[-1][1] < merge:
            merged[-1][1] = r[1]
        else:
            merged.append(r)
    return merged


def frames(path, merge=3, alpha=8):
    img = Image.open(path).convert("RGBA")
    a = img.getchannel("A").point(lambda v: 255 if v > alpha else 0)
    w, h = img.size
    px = a.load()
    rows_mask = [any(px[x, y] for x in range(0, w)) for y in range(h)]
    out = []
    for ri, (y0, y1) in enumerate(_runs(rows_mask, merge)):
        cols_mask = [any(px[x, y] for y in range(y0, y1)) for x in range(w)]
        for fi, (x0, x1) in enumerate(_runs(cols_mask, merge)):
            # Tighten vertically inside the row
            ys = [y for y in range(y0, y1) if any(px[x, y] for x in range(x0, x1))]
            out.append((ri, fi, (x0, ys[0], x1, ys[-1] + 1)))
    return img, out


if __name__ == "__main__":
    merge = int(sys.argv[sys.argv.index("--merge") + 1]) if "--merge" in sys.argv else 3
    _, fs = frames(sys.argv[1], merge)
    for ri, fi, box in fs:
        print(ri, fi, box, box[2] - box[0], box[3] - box[1])
