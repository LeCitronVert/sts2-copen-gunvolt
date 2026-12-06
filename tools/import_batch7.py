"""Imports whatever icons are in ~/Downloads/new_art (re-runnable as new art lands there):
- power icons: trimmed to their alpha, fit into a square with a small margin -> images/powers/<name>_power.png (64x64)
  and images/powers/big/<name>_power.png (256x256)
- relics (Indigo Duo / Indigo Destiny): same fit at 256x256 -> images/relics/ and images/relics/big/, plus the
  <name>_outline.png white silhouette of the icon's alpha
- rest site icons: the PSDs' flattened composite (352x232, like vanilla's) -> images/ui/rest/talk_(copen|gunvolt).png

    python3 tools/import_batch7.py
"""
import os

from PIL import Image

SRC = os.path.expanduser("~/Downloads/new_art")
IMAGES = os.path.join(os.path.dirname(__file__), "..", "StsGunvoltCopen", "images")

RELICS = ["indigo_duo", "indigo_destiny"]
REST = {"rest_copen.psd": "talk_copen.png", "talk_gunvolt.psd": "talk_gunvolt.png"}


def fit(img: Image.Image, size: int, margin: int) -> Image.Image:
    """Trims to the alpha bbox, scales to fit size - 2 * margin (keeping the aspect ratio) and centres it."""
    img = img.crop(img.getchannel("A").getbbox())
    inner = size - 2 * margin
    scale = inner / max(img.width, img.height)
    w, h = max(1, round(img.width * scale)), max(1, round(img.height * scale))
    img = img.resize((w, h), Image.LANCZOS)
    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    canvas.alpha_composite(img, ((size - w) // 2, (size - h) // 2))
    return canvas


def save(img: Image.Image, *parts: str):
    path = os.path.join(IMAGES, *parts)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    print("wrote", os.path.relpath(path, IMAGES))


def main():
    # Every other PNG in the folder is a power icon named after the power (minus "_power")
    powers = sorted(f[:-4] for f in os.listdir(SRC) if f.endswith(".png") and f[:-4] not in RELICS)
    for name in powers:
        src = Image.open(os.path.join(SRC, f"{name}.png")).convert("RGBA")
        save(fit(src, 64, 1), "powers", f"{name}_power.png")
        save(fit(src, 256, 4), "powers", "big", f"{name}_power.png")

    for name in RELICS:
        if not os.path.exists(os.path.join(SRC, f"{name}.png")):
            continue
        icon = fit(Image.open(os.path.join(SRC, f"{name}.png")).convert("RGBA"), 256, 4)
        save(icon, "relics", f"{name}.png")
        save(icon, "relics", "big", f"{name}.png")
        outline = Image.new("RGBA", icon.size, (255, 255, 255, 0))
        outline.putalpha(icon.getchannel("A"))
        save(outline, "relics", f"{name}_outline.png")

    for psd, out in REST.items():
        if not os.path.exists(os.path.join(SRC, psd)):
            continue
        # Frame 0 of a PSD is its flattened composite (layer styles included)
        save(Image.open(os.path.join(SRC, psd)).convert("RGBA"), "ui", "rest", out)


if __name__ == "__main__":
    main()
