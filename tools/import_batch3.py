"""Imports the third batch of resources from ~/Downloads/gunvolt_copen into the mod (idempotent):

- card art -> images/card_portraits/(name).png (250x190) and big/(name).png (1000x760), cover-cropped
- Luxia's cut-in art (Djinn's Wish) -> images/cutins/luxia.png
- songs: Memoria of He, Indigo Destiny (Indigo Duet), Boundless Myth (Djinn's Wish), Fateful Reincarnation,
  Vanishing World -> audio/
- Lumen's singing loop and wings (sprites/Lumen_GV3_sprite_sheet.png) -> images/sprites/lumen_idle.png, lumen_wings.png
- from sprites/berserk_and_dragon_gv.png (a packed atlas, pieces cut out by connected component): berserk Gunvolt
  -> images/sprites/gunvolt_berserk.png, the Primal Dragon's body -> images/sprites/primal_dragon.png, the blue electric
  burst -> images/fx/electric_burst.png (horizontal strip, 5 cells of 440x440)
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
LUMEN_IDLE = [(548, 436, 596, 507), (600, 436, 645, 507), (648, 436, 696, 507), (700, 436, 744, 506),
              (750, 436, 794, 506), (798, 436, 843, 506), (848, 436, 894, 507), (902, 436, 944, 506),
              (948, 436, 996, 506)]
LUMEN_WINGS = [(244, 10, 333, 99), (443, 2, 532, 91), (810, 2, 894, 91)]

# berserk_and_dragon_gv.png: components (exact bounding boxes of connected pieces)
BERSERK = (1236, 945, 1281, 988)
DRAGON = (316, 843, 469, 1071)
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


def import_sprites():
    lumen = Image.open(os.path.join(SRC, "sprites", "Lumen_GV3_sprite_sheet.png")).convert("RGBA")
    strip([lumen.crop(b) for b in LUMEN_IDLE], (52, 72)).save(out("sprites", "lumen_idle.png"))
    strip([lumen.crop(b) for b in LUMEN_WINGS], (96, 92), anchor="center").save(out("sprites", "lumen_wings.png"))

    cut = components(os.path.join(SRC, "sprites", "berserk_and_dragon_gv.png"))
    cut(BERSERK).save(out("sprites", "gunvolt_berserk.png"))
    cut(DRAGON).save(out("sprites", "primal_dragon.png"))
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
