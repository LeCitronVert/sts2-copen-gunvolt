"""Rebuilds the duo's combat sprite strips and their SpriteFrames (.tres). Safe to run again.

- Each animation is an existing strip or frames cut from the source sprite sheet (see CHARACTERS).
- Idle frames are registered on the feet (their bottom rows) so the body doesn't slide left/right, and idle plays
  ping-pong.
- Sheet frames: the first one's feet lined up with idle's, each next frame registered on the previous one.
- die (lethal hit): its own frames when the character lists a "die" animation (Copen: his old ice-blue hurt frames,
  since his hurt is now his guard), else the first frames of hit; holds on its last frame.

Usage: python3 tools/build_duo_frames.py <dir with copen_sprite_sheet.png and gunvolt_sprite_sheet.png>
"""
import sys
from pathlib import Path
from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parent.parent
SPRITES = ROOT / "StsGunvoltCopen" / "images" / "sprites"
SCENES = ROOT / "StsGunvoltCopen" / "scenes"

# cell: frame size of every strip. Each animation comes from an existing strip ("strip", file, frame count) or from
# bounding boxes (x0, y0, x1, y1) in the source sheet ("sheet", [boxes], register vertically too[, mirror]).
# All sources are read before anything is written, so a strip can be reused under another name (Copen's old attack
# is his cast). die: how many of the first hit (or die) frames play on a lethal hit. idle_play: the idle frames the loop plays
# (ping-ponged), leaving out ones that pop at the turnaround (Copen's last frame hops up, GV's last two flare the cape).
CHARACTERS = {
    "copen": dict(cell=(54, 63), die=3, idle_play=range(9), anims={
        "idle": ("strip", "copen_idle.png", 10),
        "attack": ("sheet", [(369, 196, 412, 245), (420, 196, 466, 245), (469, 196, 516, 245), (519, 196, 566, 245),
                             (569, 196, 616, 245), (619, 196, 666, 245), (666, 196, 710, 245),
                             (150, 358, 188, 411), (192, 355, 230, 411), (234, 355, 272, 411), (276, 355, 314, 411),
                             (318, 355, 356, 411), (360, 354, 401, 411), (402, 354, 437, 411)], False),
        # His old attack strip (copen_cast.png since the first run: copen_attack.png is now the sheet attack)
        "cast": ("strip", "copen_cast.png", 4),
        # Dash (Colossal Maelstrom, Final X-Shredder): his low jet dash, mirrored (it faces left on the sheet)
        "dash": ("sheet", [(696, 418, 744, 463), (748, 419, 794, 463), (798, 419, 844, 463), (845, 417, 886, 458),
                           (887, 417, 928, 458), (931, 414, 970, 455), (974, 414, 1012, 454)], False, True),
        # Hurt: his guard (arm shield up), ending on the impact flash
        "hit": ("sheet", [(150, 358, 188, 411), (192, 356, 230, 411), (234, 356, 272, 411), (276, 356, 314, 411),
                          (318, 355, 356, 411)], True),
        # Lethal hit: the ice-blue frames
        "die": ("sheet", [(335, 4, 381, 63), (391, 3, 441, 63), (447, 3, 498, 63)], True),
    }),
    "gunvolt": dict(cell=(59, 57), die=2, idle_play=range(5), anims={
        "idle": ("strip", "gunvolt_idle.png", 7),
        "attack": ("strip", "gunvolt_attack.png", 4),
        "cast": ("sheet", [(775, 215, 813, 269), (824, 214, 866, 269), (874, 214, 919, 269), (922, 214, 969, 269),
                           (972, 215, 1017, 269)], False),
        "hit": ("sheet", [(856, 388, 896, 443), (898, 391, 933, 443)], True),
    }),
}

# fps, loop. Idle plays forward then back (ping-pong): its frames don't loop back to the first one on their own.
SPEEDS = {"dash": (14.0, True), "idle": (8.0, True), "attack": (16.0, False), "cast": (10.0, False), "hit": (10.0, False), "die": (8.0, False)}
PING_PONG = {"idle"}


def alpha_set(img, rows=None):
    w, h = img.size
    a = img.getchannel("A").load()
    ys = range(h) if rows is None else range(h - rows, h)
    return {(x, y) for y in ys for x in range(w) if a[x, y]}


def best_shift(ref, pixels, rng=6, vertical=False):
    best = None
    for sx in range(-rng, rng + 1):
        for sy in (range(-rng, rng + 1) if vertical else [0]):
            score = len(ref & {(x + sx, y + sy) for x, y in pixels})
            if best is None or score > best[0]:
                best = (score, sx, sy)
    return best[1], best[2]


def split(strip, w, h, count):
    return [strip.crop((0, i * h, w, (i + 1) * h)) for i in range(count)]


def from_sheet(sheet, boxes, vertical, w, h, idle0, mirror=False):
    """Frames cut from the sheet: the first one's feet on idle's, each next one registered on the previous one."""
    baseline = idle0.getbbox()[3]  # feet row (exclusive)
    feet = [x for x, y in alpha_set(idle0) if y >= baseline - 6]
    feet_x = sum(feet) / len(feet)
    frames, pos, size = [], None, None
    for box in boxes:
        crop = sheet.crop(box)
        crop = crop.crop(crop.getbbox())
        if mirror:
            crop = ImageOps.mirror(crop)
        if crop.width > w or crop.height > h:
            raise SystemExit(f"sheet frame {box} ({crop.size}) doesn't fit the {w}x{h} cell")
        if pos is None:
            cf = [x for x, y in alpha_set(crop) if y >= crop.height - 6]
            x, y = round(feet_x - sum(cf) / len(cf)), baseline - crop.height
        else:
            # Same place as the previous frame (centered, same bottom), then nudged to overlap it best
            x, y = pos[0] + (size[0] - crop.width) // 2, pos[1] + size[1] - crop.height
            sx, sy = best_shift(alpha_set(frames[-1]), {(px + x, py + y) for px, py in alpha_set(crop)},
                                rng=5, vertical=vertical)
            x, y = x + sx, y + sy
        x = max(0, min(w - crop.width, x))
        y = max(0, min(h - crop.height, y))
        cell = Image.new("RGBA", (w, h))
        cell.alpha_composite(crop, (x, y))
        frames.append(cell)
        pos, size = (x, y), crop.size
    return frames


def build(name, cfg, sheet_dir):
    w, h = cfg["cell"]
    anims = cfg["anims"]
    strips = {}

    # Existing strips first (before any of them is overwritten)
    for anim, src in anims.items():
        if src[0] == "strip":
            strip = Image.open(SPRITES / src[1]).convert("RGBA")
            if strip.width != w:
                raise SystemExit(f"{src[1]} is {strip.width} wide, expected {w}")
            strips[anim] = split(strip, w, h, src[2])

    # Idle, registered on the feet (body doesn't slide left/right)
    idle = strips["idle"]
    feet_ref = alpha_set(idle[0], rows=12)
    registered = []
    for f in idle:
        sx, _ = best_shift(feet_ref, alpha_set(f, rows=12))
        cell = Image.new("RGBA", (w, h))
        cell.alpha_composite(f.crop(f.getbbox()), (f.getbbox()[0] + sx, f.getbbox()[1]))
        registered.append(cell)
    strips["idle"] = registered

    sheet = Image.open(Path(sheet_dir) / f"{name}_sprite_sheet.png").convert("RGBA")
    for anim, src in anims.items():
        if src[0] == "sheet":
            strips[anim] = from_sheet(sheet, src[1], src[2], w, h, strips["idle"][0], *src[3:])

    for anim, frames in strips.items():
        out = Image.new("RGBA", (w, h * len(frames)))
        for i, f in enumerate(frames):
            out.alpha_composite(f, (0, i * h))
        out.save(SPRITES / f"{name}_{anim}.png")

    write_tres(name, w, h, {k: len(v) for k, v in strips.items()}, cfg["die"], cfg.get("idle_play"))


def write_tres(name, w, h, counts, die, idle_play=None):
    files = ["idle", "attack", "cast", "hit"] + [f for f in ("die", "dash") if f in counts]
    subs, lines = [], []
    for i, f in enumerate(files):
        lines.append(f'[ext_resource type="Texture2D" path="res://StsGunvoltCopen/images/sprites/{name}_{f}.png" id="{i + 1}_{f}"]')
    for i, f in enumerate(files):
        for k in range(counts[f]):
            subs.append(f'[sub_resource type="AtlasTexture" id="AtlasTexture_{f}{k}"]\natlas = ExtResource("{i + 1}_{f}")\n'
                        f'region = Rect2(0, {k * h}, {w}, {h})\n')
    anims = {}
    for f in files:
        order = list(idle_play if f == "idle" and idle_play is not None else range(counts[f]))
        if f in PING_PONG:
            order += order[-2:0:-1]
        anims[f] = [f"{f}{k}" for k in order]
    anims["die"] = [f"{'die' if 'die' in counts else 'hit'}{k}" for k in range(die)]
    blocks = []
    for anim, frames in anims.items():
        speed, loop = SPEEDS[anim]
        fr = ", ".join('{\n"duration": 1.0,\n"texture": SubResource("AtlasTexture_%s")\n}' % t for t in frames)
        blocks.append('{\n"frames": [%s],\n"loop": %s,\n"name": &"%s",\n"speed": %s\n}' % (fr, str(loop).lower(), anim, speed))
    total = len(files) + len(subs) + 1
    text = (f'[gd_resource type="SpriteFrames" load_steps={total} format=3]\n\n' + "\n".join(lines) + "\n\n"
            + "\n".join(subs) + "\n[resource]\nanimations = [" + ", ".join(blocks) + "]\n")
    (SCENES / f"{name}_frames.tres").write_text(text)


if __name__ == "__main__":
    for character, config in CHARACTERS.items():
        build(character, config, sys.argv[1])
