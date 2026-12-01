"""Imports the third batch of resources from ~/Downloads/gunvolt_copen into the mod (idempotent):

- card art -> images/card_portraits/(name).png (250x190) and big/(name).png (1000x760), cover-cropped
- Luxia's cut-in art (Djinn's Wish) -> images/cutins/luxia.png
- songs: Memoria of He, Indigo Destiny (Indigo Duet), Boundless Myth (Djinn's Wish), Fateful Reincarnation,
  Vanishing World -> audio/
- Lumen and her wings, one frame each (sprites/Lumen_GV3_sprite_sheet.png) -> images/sprites/lumen.png, lumen_wings.png
- from sprites/berserk_and_dragon_gv.png (a packed atlas, pieces cut out by connected component): berserk Gunvolt
  -> images/sprites/gunvolt_berserk.png, the blue electric burst -> images/fx/electric_burst.png (horizontal strip, 5
  cells of 440x440), and the Primal Dragon -> images/sprites/primal_dragon.png, assembled from its body and head
  pieces with Lumen's wings spread behind (the atlas has no whole frame; it's only shown as a silhouette)
- Primal Dragon Gunvolt's cut-in art -> images/cutins/primal_dragon_gv.png

Needs numpy and scipy (pip install numpy scipy).

    python3 tools/import_batch3.py
"""
import os
import shutil

from PIL import Image

SRC = os.path.expanduser("~/Downloads/gunvolt_copen")
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "StsGunvoltCopen")
IMG = os.path.join(MOD, "images")

# source file -> card image name (the card's ID, lowercased)
CARDS = {
    "naga_strike": "naga_strike",
    "mizuchi_strike": "mizuchi_strike",
    "technos_strike": "technos_strike",
    "orochi_strike": "orochi_strike",
    "vasuki_strike": "vasuki_strike",
    "dullahan_strike": "dullahan_strike",
    "twin_shredder": "twin_shredder",
    "colossal_maelstrom": "colossal_maelstrom",
    "orbital_edge": "orbital_edge",
    "shroud_spear": "shroud_spear",
    "rising_cyclone": "rising_cyclone",
    "whirling_chopper": "whirling_chopper",
    "doomsday_charge": "doomsday_charge",
    "gatling_blitz": "gatling_blitz",
    "rolling_ripper": "rolling_ripper",
    "optic_barrier": "optic_barrier",
    "lightning_assault": "lightning_assault",
    "voltaic_buster": "voltaic_buster",
    "arc_unleash": "arc_unleash",
    "memoria_of_he": "memoria_of_he",
    "indigo_destiny": "indigo_duet",
    "djinns_wish": "djinns_wish",
    "fateful_reincarnation": "fateful_reincarnation",
    "vanishing_world": "vanishing_world",
}

SONGS = ["memoria_of_he", "indigo_destiny", "boundless_myth", "fateful_reincarnation", "vanishing_world"]


def out(*parts):
    path = os.path.join(IMG, *parts)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    return path


def cover(img, size):
    w, h = img.size
    tw, th = size
    scale = max(tw / w, th / h)
    img = img.resize((max(tw, round(w * scale)), max(th, round(h * scale))), Image.LANCZOS)
    w, h = img.size
    left, top = (w - tw) // 2, (h - th) // 2
    return img.crop((left, top, left + tw, top + th))


# Lumen (Lumen_GV3_sprite_sheet.png): her 9-frame singing loop (bottom row) and 3 butterfly wing frames
LUMEN = (548, 436, 596, 507)
LUMEN_WING = (443, 2, 532, 91)
LUMEN_IDLE = [(548, 436, 596, 507), (600, 436, 645, 507), (648, 436, 696, 507), (700, 436, 744, 506),
              (750, 436, 794, 506), (798, 436, 843, 506), (848, 436, 894, 507), (902, 436, 944, 506),
              (948, 436, 996, 506)]
LUMEN_WINGS = [(244, 10, 333, 99), (443, 2, 532, 91), (810, 2, 894, 91)]

# berserk_and_dragon_gv.png: components (exact bounding boxes of connected pieces)
BERSERK = (1204, 1053, 1235, 1102)
DRAGON_BODY = (316, 843, 469, 1071)
DRAGON_HEAD = (376, 768, 478, 842)
BURST = [(238, 1173, 426, 1361), (12, 858, 302, 1147), (19, 487, 356, 824), (504, 16, 895, 406), (25, 20, 455, 449)]


def strip(cells, size, vertical=True, anchor="bottom"):
    cw, ch = size
    sheet = Image.new("RGBA", (cw, ch * len(cells)) if vertical else (cw * len(cells), ch), (0, 0, 0, 0))
    for i, c in enumerate(cells):
        x = (cw - c.width) // 2
        y = ch - c.height if anchor == "bottom" else (ch - c.height) // 2
        sheet.paste(c, (x, i * ch + y) if vertical else (i * cw + x, y), c)
    return sheet


def components(path):
    """The sheet and a function cutting out the connected piece with exactly that bounding box (alone)."""
    import numpy as np
    from scipy import ndimage

    img = Image.open(path).convert("RGBA")
    a = np.array(img)
    opaque = a[:, :, 3] > 8
    # Pieces as they are, and with 1px gaps bridged (the small sprites have detached pixels)
    boxes = {}
    for mask in (opaque, ndimage.binary_dilation(opaque, iterations=1)):
        labels, _ = ndimage.label(mask)
        for index, sl in enumerate(ndimage.find_objects(labels), start=1):
            boxes.setdefault((sl[1].start, sl[0].start, sl[1].stop, sl[0].stop), (labels, index))

    def cut(box):
        labels, index = boxes[box]
        x0, y0, x1, y1 = box
        piece = a[y0:y1, x0:x1].copy()
        piece[labels[y0:y1, x0:x1] != index] = 0
        return Image.fromarray(piece)

    return cut


def jagged(piece, side, depth, period=14):
    """Cuts a piece's straight clipped edge (it was cut off in the atlas) into spikes."""
    import numpy as np

    a = np.array(piece)
    h, w = a.shape[:2]
    for y in range(h):
        d = int(depth * (0.5 + 0.5 * abs(((y / period) % 2) - 1)))
        if side == "right":
            a[y, w - d:] = 0
        else:
            a[y, :d] = 0
    return Image.fromarray(a)


def primal_dragon(body, head, wing):
    """The dragon facing right: body, head up on its right shoulder, Lumen's wings split and spread behind."""
    import numpy as np

    body = jagged(jagged(body, "right", 22), "left", 8)
    head = jagged(head, "left", 10, period=10)
    a = np.array(wing)
    a[:, :, 3] = np.where(a[:, :, 3] > 60, 255, 0)  # solid, for the silhouette
    wing = Image.fromarray(a)
    wing = wing.resize((wing.width * 3, wing.height * 3), Image.NEAREST)
    half = wing.width // 2
    left = wing.crop((0, 0, half, wing.height)).rotate(22, expand=True, resample=Image.NEAREST)
    right = wing.crop((half, 0, wing.width, wing.height)).rotate(-22, expand=True, resample=Image.NEAREST)

    canvas = Image.new("RGBA", (900, 700))
    bx, by = (900 - body.width) // 2, 700 - body.height
    cx = bx + body.width // 2
    canvas.alpha_composite(left, (cx - 15 - left.width, by - 160))
    canvas.alpha_composite(right, (cx + 15, by - 160))
    canvas.alpha_composite(body, (bx, by))
    canvas.alpha_composite(head, (bx + 85, by - 55))
    return canvas.crop(canvas.getbbox())


def import_sprites():
    lumen = Image.open(os.path.join(SRC, "sprites", "Lumen_GV3_sprite_sheet.png")).convert("RGBA")
    lumen.crop(LUMEN).save(out("sprites", "lumen.png"))
    lumen.crop(LUMEN_WING).save(out("sprites", "lumen_wings.png"))
    for stale in ("lumen_idle.png", "lumen_idle.png.import"):
        if os.path.exists(out("sprites", stale)):
            os.remove(out("sprites", stale))

    cut = components(os.path.join(SRC, "sprites", "berserk_and_dragon_gv.png"))
    cut(BERSERK).save(out("sprites", "gunvolt_berserk.png"))
    primal_dragon(cut(DRAGON_BODY), cut(DRAGON_HEAD), lumen.crop(LUMEN_WING)).save(out("sprites", "primal_dragon.png"))
    strip([cut(b) for b in BURST], (440, 440), vertical=False, anchor="center").save(out("fx", "electric_burst.png"))
    shutil.copyfile(os.path.join(SRC, "skills_cut_in", "primal_dragon_gv.png"), out("cutins", "primal_dragon_gv.png"))


def main():
    for src, name in CARDS.items():
        img = Image.open(os.path.join(SRC, "cards", src + ".png")).convert("RGBA")
        cover(img, (1000, 760)).save(out("card_portraits", "big", name + ".png"))
        cover(img, (250, 190)).save(out("card_portraits", name + ".png"))
    shutil.copyfile(os.path.join(SRC, "skills_cut_in", "luxia.png"), out("cutins", "luxia.png"))
    for song in SONGS:
        shutil.copyfile(os.path.join(SRC, "songs", song + ".mp3"), os.path.join(MOD, "audio", song + ".mp3"))
    import_sprites()


if __name__ == "__main__":
    main()
