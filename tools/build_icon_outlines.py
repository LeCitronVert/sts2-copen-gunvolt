"""Builds the white silhouettes the game draws (tinted) behind character icons, from the icons' alpha. Re-runnable.

- images/charui/character_icon_copen_gunvolt_outline.png: same size as the icon (the game draws both in the same rect)
- images/ui/head_(copen|gunvolt)_outline.png: PAD px larger than the head on each side, since the heads touch their
  image's edges (GvcUi.HeadOutlineMargin places them: keep it in sync with PAD and the heads' size)

    python3 tools/build_icon_outlines.py
"""
import os

from PIL import Image, ImageDraw

IMAGES = os.path.join(os.path.dirname(__file__), "..", "StsGunvoltCopen", "images")
PAD = 3  # On the 66px heads; about vanilla's outline width (4px on 88px)


def silhouette(icon: Image.Image, radius: int, pad: int) -> Image.Image:
    """The icon's shape in white, grown by radius, on a canvas pad px larger on each side."""
    alpha = icon.convert("RGBA").getchannel("A")
    mask = Image.new("L", (icon.width + 2 * pad, icon.height + 2 * pad), 0)
    for dx in range(-radius, radius + 1):
        for dy in range(-radius, radius + 1):
            if dx * dx + dy * dy <= radius * radius + 1:
                mask.paste(255, (pad + dx, pad + dy), alpha)
    # Fill the holes: whatever the outside can't reach. The extra border keeps the outside in one piece
    outside = Image.new("L", (mask.width + 2, mask.height + 2), 0)
    outside.paste(mask.point(lambda a: 255 if a else 0), (1, 1))
    ImageDraw.floodfill(outside, (0, 0), 128)
    holes = outside.crop((1, 1, mask.width + 1, mask.height + 1)).point(lambda a: 255 if a == 0 else 0)
    mask.paste(255, (0, 0), holes)
    result = Image.new("RGBA", mask.size, (255, 255, 255, 0))
    result.putalpha(mask)
    return result


def build(folder: str, name: str, radius: int, pad: int):
    path = os.path.join(IMAGES, folder, f"{name}_outline.png")
    silhouette(Image.open(os.path.join(IMAGES, folder, f"{name}.png")), radius, pad).save(path)
    print("wrote", os.path.relpath(path, IMAGES))


def main():
    build("charui", "character_icon_copen_gunvolt", radius=6, pad=0)
    for head in ("head_copen", "head_gunvolt"):
        build("ui", head, radius=PAD, pad=PAD)


if __name__ == "__main__":
    main()
