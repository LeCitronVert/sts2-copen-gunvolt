"""Imports the fourth batch of resources from ~/Downloads/gunvolt_copen into the mod (idempotent):

- card art -> images/card_portraits/(name).png (250x190) and big/(name).png (1000x760), cover-cropped
  (IP: Quinn has no card art yet: it uses the placeholder)
- Image Pulse sprites (Quinn, Xiao Wu, Lola Bot) -> images/sprites/(name)_idle.png and their head buff icon
  -> images/powers/(name)_power.png and big/
- Dogvolt (sprites/dogvolt_and_pupvolt.png, his standing loop) -> images/sprites/dogvolt_idle.png (vertical strip)
- Pupvolt (same sheet, his flying loop) -> images/sprites/pupvolt_idle.png (vertical strip)

    python3 tools/import_batch4.py
"""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from import_batch2 import cover, head_icon, out, strip  # noqa: E402
from sheet_frames import frames  # noqa: E402

SRC = os.path.expanduser("~/Downloads/gunvolt_copen")

# source file -> card image name (the card's ID, lowercased)
CARDS = {
    "dogvolt": "dogvolt",
    "pupvolt": "pupvolt",
    "avenger_form": "avenger_form",
    "mighty_gunvolt": "mighty_gv",
    "blaster_master": "blaster_master",
    "phantom_scythe": "phantom_scythe",
    "neon_ray": "neon_ray",
    "vector_scrapper": "vector_scrapper",
    "rising_inferno": "rising_inferno",
    "spiral_dune": "spiral_dune",
    "fatal_round": "fatal_round",
    "dual_cutter": "dual_cutter",
    "mictis_noct": "mistic_noct",
    "quill_signet": "quill_signet",
    "prevasion_chain": "prevasion_chain",
    "ip_xiao_wu": "ip_xiao_wu",
    "ip_giant_bot": "ip_lola_bot",
    "cychronicle": "cychronicle",
    "mission_control": "mission_control",
}

SHEET = os.path.join(SRC, "sprites", "dogvolt_and_pupvolt.png")
# Dogvolt standing (row 5 of the sheet) and Pupvolt flying (the small frames right of the big bursts)
DOGVOLT_ROW = 5
PUPVOLT_AREA = (515, 222, 1024, 310)
PUPVOLT_FRAMES = range(1, 9)


def import_cards():
    for src, name in CARDS.items():
        img = Image.open(os.path.join(SRC, "cards", src + ".png")).convert("RGBA")
        cover(img, (1000, 760)).save(out("card_portraits", "big", name + ".png"))
        cover(img, (250, 190)).save(out("card_portraits", name + ".png"))


def save_ip(name, img, head_box=None):
    img = img.crop(img.getbbox())
    sheet, (cw, ch) = strip([img])
    sheet.save(out("sprites", name + "_idle.png"))
    icon = head_icon(img, box=head_box)
    icon.save(out("powers", name + "_power.png"))
    icon.save(out("powers", "big", name + "_power.png"))
    print(f"IP {name}: {cw}x{ch}")


def import_ips():
    sprite = lambda f: Image.open(os.path.join(SRC, "sprites", f)).convert("RGBA")  # noqa: E731
    save_ip("ip_quinn", sprite("Quinn_sprite.png"))
    save_ip("ip_xiao_wu", sprite("Xiao_sprite.png"))
    # Lola Bot: her eye/face plate as the icon
    save_ip("ip_lola_bot", sprite("lola_bot.png"), head_box=(20, 40, 110, 130))


def import_companions():
    img, fs = frames(SHEET, 2)
    dog = [img.crop(box) for r, f, box in fs if r == DOGVOLT_ROW]
    sheet, (cw, ch) = strip(dog)
    sheet.save(out("sprites", "dogvolt_idle.png"))
    print(f"dogvolt: {cw}x{ch}, {len(dog)} frames")

    area = Image.open(SHEET).convert("RGBA").crop(PUPVOLT_AREA)
    tmp = out("sprites", "_pup_area.png")
    area.save(tmp)
    try:
        aimg, afs = frames(tmp, 2)
        pup = [aimg.crop(box) for r, f, box in afs if r == 0 and f in PUPVOLT_FRAMES]
    finally:
        os.remove(tmp)
    sheet, (cw, ch) = strip(pup)
    sheet.save(out("sprites", "pupvolt_idle.png"))
    print(f"pupvolt: {cw}x{ch}, {len(pup)} frames")


def main():
    import_cards()
    import_ips()
    import_companions()


if __name__ == "__main__":
    main()
