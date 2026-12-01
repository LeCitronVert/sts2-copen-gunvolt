"""Builds the run-in-place strips used by the character select → run transition (gvc_transition.gdshader).

- Gunvolt: his run-and-gun cycle (top row of the sheet).
- Copen: his dash cycle (normal colours only, the pale-haired flash frames are left out), flipped to face right.
- Frames are registered on the head/torso (top part of the body), so the body stays put and only the legs/cape move.
- Output: horizontal strips, one equal cell per frame, with PAD transparent pixels around the body so the shader's
  glow has room inside the cell.

Usage: python3 tools/build_transition_frames.py <dir with copen_sprite_sheet.png and gunvolt_sprite_sheet.png>
"""
import sys
from pathlib import Path
from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "StsGunvoltCopen" / "images" / "fx"
PAD = 12

# Gunvolt's 9 run frames: exact boxes, nothing else inside them.
GUNVOLT_BOXES = [(359, 1, 421, 57), (433, 1, 497, 57), (508, 1, 572, 57), (582, 1, 644, 57), (655, 1, 717, 57),
                 (728, 1, 792, 57), (804, 1, 867, 57), (877, 1, 938, 57), (951, 1, 1013, 57)]

# Copen's dash frames touch each other: nominal left edges, the real cut is the emptiest column near each one.
COPEN_ROW = (466, 516)
COPEN_EDGES = [368, 410, 452, 494, 536, 578, 620, 662, 704]


def emptiest_column(img, x, y0, y1, rng=5):
    a = img.getchannel("A").load()
    return min(range(x - rng, x + rng + 1), key=lambda c: (sum(1 for y in range(y0, y1) if a[c, y] > 8), abs(c - x)))


def trim(img):
    return img.crop(img.getbbox())


def components(img):
    a = img.getchannel("A").load()
    w, h = img.size
    seen, comps = set(), []
    for y in range(h):
        for x in range(w):
            if a[x, y] > 8 and (x, y) not in seen:
                stack, comp = [(x, y)], []
                seen.add((x, y))
                while stack:
                    px, py = stack.pop()
                    comp.append((px, py))
                    for dx in (-1, 0, 1):
                        for dy in (-1, 0, 1):
                            q = (px + dx, py + dy)
                            if 0 <= q[0] < w and 0 <= q[1] < h and q not in seen and a[q] > 8:
                                seen.add(q)
                                stack.append(q)
                comps.append(comp)
    return comps


def body_only(img):
    """Keeps the body (largest blob) and the loose bits inside its bounds; drops effects and neighbours' edges."""
    comps = components(img)
    body = max(comps, key=len)
    bx0, by0 = min(x for x, _ in body), min(y for _, y in body)
    bx1, by1 = max(x for x, _ in body), max(y for _, y in body)
    keep = set(body)
    for c in comps:
        # (small bits lying on the ground line are dash sparks, not armour)
        on_ground = len(c) < 30 and min(y for _, y in c) >= by1 - 3
        if c is not body and not on_ground and all(bx0 <= x <= bx1 and by0 <= y <= by1 for x, y in c):
            keep.update(c)
    out = Image.new("RGBA", img.size)
    src, dst = img.load(), out.load()
    for p in keep:
        dst[p] = src[p]
    return trim(out)


def copen_frames(sheet):
    y0, y1 = COPEN_ROW
    cuts = [emptiest_column(sheet, x, y0, y1) for x in COPEN_EDGES]
    frames = []
    for left, right in zip(cuts, cuts[1:]):
        frames.append(ImageOps.mirror(body_only(sheet.crop((left, y0, right, y1)))))
    return frames


def gunvolt_frames(sheet):
    return [trim(sheet.crop(b)) for b in GUNVOLT_BOXES]


def alpha_points(img, top_fraction):
    a = img.getchannel("A").load()
    rows = int(img.height * top_fraction)
    return {(x, y) for y in range(rows) for x in range(img.width) if a[x, y] > 8}


def register(frames, top_fraction=0.45, rng=8):
    """Positions of each frame so their top part (head/torso) overlaps the first frame's best."""
    ref = alpha_points(frames[0], top_fraction)
    positions = [(0, 0)]
    for f in frames[1:]:
        pts = alpha_points(f, top_fraction)
        best = max(((len(ref & {(x + sx, y + sy) for x, y in pts}), -abs(sx) - abs(sy), sx, sy)
                    for sx in range(-rng, rng + 1) for sy in range(-rng, rng + 1)))
        positions.append((best[2], best[3]))
    return positions


def build(name, frames):
    positions = register(frames)
    xs0 = min(x for x, _ in positions)
    ys0 = min(y for _, y in positions)
    xs1 = max(x + f.width for (x, _), f in zip(positions, frames))
    ys1 = max(y + f.height for (_, y), f in zip(positions, frames))
    cw, ch = xs1 - xs0 + 2 * PAD, ys1 - ys0 + 2 * PAD
    strip = Image.new("RGBA", (cw * len(frames), ch))
    for i, (f, (x, y)) in enumerate(zip(frames, positions)):
        strip.alpha_composite(f, (i * cw + x - xs0 + PAD, y - ys0 + PAD))
    strip.save(OUT / f"transition_{name}_run.png")
    print(f"{name}: {len(frames)} frames, cell {cw}x{ch}")


if __name__ == "__main__":
    src = Path(sys.argv[1])
    build("gunvolt", gunvolt_frames(Image.open(src / "gunvolt_sprite_sheet.png").convert("RGBA")))
    build("copen", copen_frames(Image.open(src / "copen_sprite_sheet.png").convert("RGBA")))
