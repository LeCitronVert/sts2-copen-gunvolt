"""Imports the multiplayer batch and Kirin's Rite animations from ~/Downloads/gunvolt_copen:
- card art (Septimal Gift, IP: Dragon Saviours, IP: Kamizono Family) -> images/card_portraits(/big)
- IP: Dragon Saviours (Kirin + Dogvolt) and IP: Kamizono Family (Nori + Mytyl): idle strips facing right + buff icons
- Kirin's Rite animations -> images/sprites/kirin_(slash|dash|finish).png, vertical strips of same-size cells cut on
  the sheet's 128 px grid (so the body doesn't jump between frames), bottom-aligned

    python3 tools/import_batch5.py
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from import_batch2 import SRC, cover, head_icon, out, sheet_cells, strip  # noqa: E402
from sheet_frames import frames  # noqa: E402

KIRIN_SHEET = os.path.join(SRC, "sprites", "kirin_sprite_sheet.png")
GRID = 128

CARDS = {
    "septimal_gift": "septimal_gift",
    "ip_dragon_saviours": "ip_dragon_saviours",
    "IP_kamizono_family": "ip_kamizono_family",
}


def import_cards():
    for src, name in CARDS.items():
        img = Image.open(os.path.join(SRC, "cards", src + ".png")).convert("RGBA")
        cover(img, (1000, 760)).save(out("card_portraits", "big", name + ".png"))
        cover(img, (250, 190)).save(out("card_portraits", name + ".png"))


# ── Kirin's Rites ────────────────────────────────────────────────────────────

def grid_cells(row, picks):
    """Frames of a sheet row, each cut as its whole 128 px grid cell (keeps the body's registration)."""
    img, fs = frames(KIRIN_SHEET, 6)
    boxes = [box for r, f, box in fs if r == row]
    top = min(b[1] for b in boxes)
    bottom = max(b[3] for b in boxes)
    cells = []
    for f in picks:
        x0 = boxes[f][0] // GRID * GRID
        cells.append(img.crop((x0, top, x0 + GRID, bottom)))
    return cells


def trim_common(cells):
    """Crops every cell to the union of their content, so the strip stays as small as it can."""
    boxes = [c.getbbox() for c in cells]
    box = (min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))
    return [c.crop(box) for c in cells]


def save_anim(name, cells):
    cells = trim_common(cells)
    sheet, (cw, ch) = strip(cells)
    sheet.save(out("sprites", name + ".png"))
    print(f"{name}: {cw}x{ch}, {len(cells)} frames")


def import_kirin():
    # Divine Ruin Arc: sword drawn back, then the downward cleave
    save_anim("kirin_slash", grid_cells(4, range(5)))
    # Pale Mist Refined: the dash with its slash trail, then the low finishing stance
    save_anim("kirin_dash", grid_cells(31, range(10)))
    save_anim("kirin_finish", grid_cells(5, range(4, 9)))


# ── Duo Image Pulses ─────────────────────────────────────────────────────────

def mirrored(img):
    return img.transpose(Image.FLIP_LEFT_RIGHT)


def pair(back, front, gap=-6):
    """Two characters side by side (back on the left), feet aligned."""
    w = back.width + front.width + gap
    h = max(back.height, front.height)
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    img.alpha_composite(back, (0, h - back.height))
    img.alpha_composite(front, (back.width + gap, h - front.height))
    return img


def save_ip(name, cells, icon_source, icon_box=None):
    sheet, (cw, ch) = strip(cells)
    sheet.save(out("sprites", name + "_idle.png"))
    icon = head_icon(icon_source, box=icon_box)
    icon.save(out("powers", name + "_power.png"))
    icon.save(out("powers", "big", name + "_power.png"))
    print(f"IP {name}: {cw}x{ch}, {len(cells)} frames")


def import_ips():
    # Dragon Saviours: Kirin (already faces right) and Dogvolt (faces left: mirrored)
    kirin = sheet_cells(KIRIN_SHEET, [(0, 0), (0, 1)])
    dog_sheet = Image.open(out("sprites", "dogvolt_idle.png")).convert("RGBA")
    dog = [mirrored(dog_sheet.crop((0, i * 30, 77, (i + 1) * 30))) for i in range(6)]
    dog = [d.crop(d.getbbox()) for d in dog]
    cells = [pair(kirin[i % 2], dog[i], gap=-4) for i in range(6)]
    # Its icon: Dogvolt's head (on his right once mirrored)
    save_ip("ip_dragon_saviours", cells, dog[0], icon_box=(dog[0].width - 30, 0, dog[0].width, 30))

    # Kamizono Family: Nori behind Mytyl (both face left: mirrored)
    nori = mirrored(Image.open(os.path.join(SRC, "image_pulses", "Nori_sprite.png")).convert("RGBA"))
    mytyl = mirrored(Image.open(os.path.join(SRC, "image_pulses", "Mytyl_sprite.png")).convert("RGBA"))
    nori, mytyl = nori.crop(nori.getbbox()), mytyl.crop(mytyl.getbbox())
    save_ip("ip_kamizono_family", [pair(nori, mytyl)], mytyl)


def main():
    import_cards()
    import_kirin()
    import_ips()


if __name__ == "__main__":
    main()
