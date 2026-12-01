"""Imports the second batch of resources from ~/Downloads/gunvolt_copen into the mod (idempotent):

- card art -> images/card_portraits/(name).png (250x190) and big/(name).png (1000x760), cover-cropped
- Image Pulse sprites -> images/sprites/(name)_idle.png (vertical strip of frames) and their buff icon (the head,
  128x128, pixelated) -> images/powers/(name)_power.png and big/
- skill effects -> images/fx/(name).png (horizontal strip of same-size cells, centred) and prints each cell size
- Kirin's dialogue portrait and cut-ins, Lola's Darkness Trigger idle + cut-in art, Beyond the Blue's song

    python3 tools/import_batch2.py
"""
import os
import shutil
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from sheet_frames import frames  # noqa: E402

SRC = os.path.expanduser("~/Downloads/gunvolt_copen")
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "StsGunvoltCopen")
IMG = os.path.join(MOD, "images")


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


# ── Cards: source file -> card image name (the card's ID, lowercased) ─────────
CARDS = {
    "anchor_nexus": "anchor_nexus",
    "astrasphere": "astrasphere",
    "beyond_the_blue": "beyond_the_blue",
    "crashbolt": "crashbolt",
    "cryo_flash": "cryo_flash",
    "darkness_trigger": "darkness_trigger",
    "divine_ruin_arc": "divine_ruin_arc",
    "dragonsphere": "dragonsphere",
    "galvanic_patch": "galvanic_patch",
    "grand_stratzier": "grand_strizer",
    "handmade_necklace": "handmade_necklace",
    "infinite_surge": "infinite_surge",
    "ip_asimov": "ip_asimov",
    "ip_asure_striker_asimov": "ip_asimov_azure_striker",
    "ip_joule": "ip_joule",
    "ip_kirin": "ip_kirin",
    "ip_kirin_xx": "ip_kirin_xx",
    "ip_mother": "ip_mother",
    "ip_muse_zonda": "ip_muse_zonda",
    "ip_mytyl": "ip_mytyl",
    "ip_nori": "ip_nori",
    "ip_nova": "ip_nova",
    "ip_zed": "ip_zed",
    "ip_zonda": "ip_zonda",
    "lock_on_flashfield": "lock_on_flashfield",
    "luxcalibur": "luxcalibur",
    "muses_kiss": "muses_kiss",
    "pale_mist_refined": "pale_mist_refined",
    "photon_detonator": "photon_detonator",
    "septimal_burst": "septimal_burst",
    "septimal_shield": "septimal_shield",
    "septimal_surge": "septimal_surge",
    "shadowstriker": "shadowstriker",
    "voltaic_chains": "voltaic_chains",
}


def import_cards():
    for src, name in CARDS.items():
        img = Image.open(os.path.join(SRC, "cards", src + ".png")).convert("RGBA")
        cover(img, (1000, 760)).save(out("card_portraits", "big", name + ".png"))
        cover(img, (250, 190)).save(out("card_portraits", name + ".png"))


# ── Image Pulses ─────────────────────────────────────────────────────────────

def strip(cells, size=None, anchor="bottom", vertical=True):
    """Packs frames into a strip of same-size cells (centred horizontally; bottom- or centre-aligned)."""
    cw = size[0] if size else max(c.width for c in cells)
    ch = size[1] if size else max(c.height for c in cells)
    sheet = Image.new("RGBA", (cw, ch * len(cells)) if vertical else (cw * len(cells), ch), (0, 0, 0, 0))
    for i, c in enumerate(cells):
        x = (cw - c.width) // 2
        y = ch - c.height if anchor == "bottom" else (ch - c.height) // 2
        if vertical:
            sheet.paste(c, (x, i * ch + y))
        else:
            sheet.paste(c, (i * cw + x, y))
    return sheet, (cw, ch)


def head_icon(frame, ratio=0.8, box=None):
    """The top of a sprite (its head) as a 128x128 pixelated icon (box: the head, when it isn't on top)."""
    if box:
        head = frame.crop(box)
        side = head.width
        head = head.resize((side * (112 // side), side * (112 // side)), Image.NEAREST)
        icon = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
        icon.paste(head, ((128 - head.width) // 2, (128 - head.height) // 2))
        return icon
    frame = frame.crop(frame.getbbox())
    w, h = frame.size
    side = max(8, round(min(w, h * 0.5) * ratio))
    alpha = frame.getchannel("A").load()
    xs = [x for y in range(min(h, side)) for x in range(w) if alpha[x, y] > 8]
    cx = sum(xs) / len(xs) if xs else w / 2
    left = int(max(0, min(w - side, cx - side / 2)))
    head = frame.crop((left, 0, left + side, side))
    scale = max(1, 112 // side)
    head = head.resize((side * scale, side * scale), Image.NEAREST)
    icon = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    icon.paste(head, ((128 - head.width) // 2, (128 - head.height) // 2))
    return icon


def sheet_cells(path, picks, merge=6):
    img, fs = frames(path, merge)
    boxes = {(r, f): box for r, f, box in fs}
    return [img.crop(boxes[p]) for p in picks]


def save_ip(name, cells, head_box=None):
    sheet, (cw, ch) = strip(cells)
    sheet.save(out("sprites", name + "_idle.png"))
    icon = head_icon(cells[0], box=head_box)
    icon.save(out("powers", name + "_power.png"))
    icon.save(out("powers", "big", name + "_power.png"))
    print(f"IP {name}: {cw}x{ch}, {len(cells)} frames")


def single(file):
    img = Image.open(os.path.join(SRC, "image_pulses", file)).convert("RGBA")
    return img.crop(img.getbbox())


def import_ips():
    save_ip("ip_nori", [single("Nori_sprite.png")])
    save_ip("ip_mytyl", [single("Mytyl_sprite.png")])
    save_ip("ip_joule", [single("Joule_sprite.png")])
    save_ip("ip_zonda_female", [single("female_zonda.png")])
    save_ip("ip_zonda_male", [single("male_zonda.png")])
    save_ip("ip_muse_zonda", [single("muse_zonda.png")])
    save_ip("ip_asimov", [single("Asimov_sprite.png")])
    save_ip("ip_asimov_azure_striker", [single("Asimov_azure_striker.png")])
    save_ip("ip_mother", [single("Mother_Kohaku_Sprite.png")], head_box=(7, 22, 31, 46))
    save_ip("ip_nova", sheet_cells(os.path.join(SRC, "image_pulses", "nova_sprite.png"), [(0, i) for i in range(1, 13)]))
    kirin = sheet_cells(os.path.join(SRC, "sprites", "kirin_sprite_sheet.png"), [(0, 0), (0, 1)])
    save_ip("ip_kirin", kirin)
    save_ip("ip_kirin_xx", kirin)
    # Zonda's buff icon is the female form (the one shown first)
    shutil.copy(out("powers", "ip_zonda_female_power.png"), out("powers", "ip_zonda_power.png"))
    shutil.copy(out("powers", "ip_zonda_female_power.png"), out("powers", "big", "ip_zonda_power.png"))
    save_ip("ip_zed", [Image.open(os.path.join(SRC, "sprites", "Zed_sprite.png")).convert("RGBA")])


# ── Skill effects (horizontal strips) ────────────────────────────────────────
FX = {
    # name: (sheet, picks)
    "astrasphere_orb": ("astra_sphere.png", [(0, i) for i in (6, 7, 8, 9)]),
    "astrasphere_hit": ("astra_sphere.png", None),  # row 1, real frames only
    "luxcalibur_burst": ("Luxcalibur_full.png", [(0, i) for i in (0, 1, 2, 3)]),
    "luxcalibur_blade": ("Luxcalibur_full.png", [(0, i) for i in range(10, 18)]),
    "voltaic_chain": ("voltaic_chains.png", [(0, 0), (0, 1), (0, 2)]),
    "voltaic_chain_lit": ("voltaic_chains.png", [(1, 0), (1, 1)]),
    "voltaic_bolt": ("voltaic_chains.png", [(1, 3), (1, 4), (1, 5), (2, 0)]),
    "grand_strizer_burst": ("grand_strizer.png", [(0, i) for i in (0, 1, 2)]),
    "grand_strizer_blade": ("grand_strizer.png", [(0, i) for i in range(3, 13)]),
    "crashbolt": ("crashbolt.png", [(0, i) for i in range(8)]),
    "dragonsphere": ("dragonsphere.png", [(0, i) for i in range(10)]),
}


def import_fx():
    for name, (file, picks) in FX.items():
        path = os.path.join(SRC, "sprites", file)
        if picks is None:
            img, fs = frames(path, 6)
            cells = [img.crop(box) for r, f, box in fs if r == 1 and box[2] - box[0] >= 15 and box[3] - box[1] >= 15]
        else:
            cells = sheet_cells(path, picks)
        sheet, (cw, ch) = strip(cells, anchor="center", vertical=False)
        sheet.save(out("fx", name + ".png"))
        print(f"FX {name}: {cw}x{ch}, {len(cells)} frames")


# ── Characters: Kirin, Lola's Darkness Trigger, songs ────────────────────────

def import_characters():
    shutil.copy(os.path.join(SRC, "dialogues", "kirin.png"), out("portraits", "kirin_portrait.png"))
    shutil.copy(os.path.join(SRC, "skills_cut_in", "kirin.png"), out("cutins", "kirin.png"))
    shutil.copy(os.path.join(SRC, "skills_cut_in", "kirin_xx.png"), out("cutins", "kirin_xx.png"))

    lola = sheet_cells(os.path.join(SRC, "image_pulses", "Lola_Darkness_Trigger_sheet.png"), [(0, i) for i in range(6)])
    sheet, (cw, ch) = strip(lola)
    sheet.save(out("sprites", "lola_darkness_idle.png"))
    print(f"Lola darkness: {cw}x{ch}, {len(lola)} frames")
    # Cut-in art: her first frame, pixel-scaled, in deep purple, on a transparent 16:10 canvas
    big = lola[0].resize((lola[0].width * 8, lola[0].height * 8), Image.NEAREST)
    r, g, b, a = big.split()
    grey = Image.merge("RGB", (r, g, b)).convert("L")
    purple = Image.merge("RGBA", (
        grey.point(lambda v: int(40 + v * 0.55)),
        grey.point(lambda v: int(v * 0.25)),
        grey.point(lambda v: int(70 + v * 0.7)),
        a))
    canvas = Image.new("RGBA", (1000, 625), (0, 0, 0, 0))
    canvas.paste(purple, ((1000 - purple.width) // 2, 625 - purple.height + 20), purple)
    canvas.save(out("cutins", "lola_darkness.png"))
    icon = head_icon(lola[0], box=(27, 9, 51, 33))
    icon.save(out("powers", "darkness_trigger_power.png"))
    icon.save(out("powers", "big", "darkness_trigger_power.png"))

    os.makedirs(os.path.join(MOD, "audio"), exist_ok=True)
    for song in ("beyond_the_blue", "beyond_probability"):
        shutil.copy(os.path.join(SRC, "songs", song + ".mp3"), os.path.join(MOD, "audio", song + ".mp3"))


if __name__ == "__main__":
    import_cards()
    import_ips()
    import_fx()
    import_characters()
