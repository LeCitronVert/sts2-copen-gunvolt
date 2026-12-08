"""Builds the superbosses' (Nova, Asimov) combat sprite strips, SpriteFrames (.tres) and visuals scenes (.tscn), and
copies their other art (dialogue portraits, skill cut-ins, music). Safe to run again.

- Frames are cut from the source sheet with tools/sheet_frames.py and picked by "row.frame" index (run
  sheet_frames.py on the sheet to see them).
- Every frame of a boss goes in one cell size (the biggest frame), standing on the cell's bottom, centered.
- Strips are vertical (like the duo's): images/sprites/boss_<name>_<anim>.png.
- Animation names are the lowercase trigger names BaseLib looks for (CreatureCmd.TriggerAnim "AttackHeavy" -> "attackheavy").
- Both sheets face right: the scenes flip them (flip_h) so they face the players.

Usage: python3 tools/build_boss_frames.py [<gunvolt_copen asset dir>]   (default ~/Downloads/gunvolt_copen)
"""
import shutil
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
from sheet_frames import frames  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
RES = ROOT / "StsGunvoltCopen"
SPRITES = RES / "images" / "sprites"
SCENES = RES / "scenes"


def rng(row, a, b):
    return [(row, i) for i in range(a, b + 1)]


# anim: (frames, fps, loop)
BOSSES = {
    "nova": dict(sheet="image_pulses/nova_sprite.png", scale=4, anims={
        "idle": (rng(1, 40, 43), 6, True),  # standing (row 0, 1-13 leans forward and back)
        "attack": (rng(0, 46, 52) + rng(1, 0, 3), 14, False),
        "attackmulti": (rng(0, 17, 24), 14, False),
        "cast": (rng(1, 21, 27), 10, False),
        "surge": (rng(1, 4, 10) + [(1, 33), (1, 34), (1, 33), (1, 34)], 10, False),
        "hit": ([(1, 31), (1, 32)], 8, False),
        "die": ([(1, 31), (1, 32)], 6, False),
        "float": ([(1, 29), (1, 30)], 6, True),  # curled up in his energy sphere (row 0, 14-16 is a dash)
    }),
    "asimov": dict(sheet="sprites/boss_asimov.png", scale=4, anims={
        # Normal (coat) form, before the transformation (cutscene only). The sheet has no idle loop for it (31-37 is
        # him taking his glasses off), so he holds his standing frame
        "normal_idle": ([(1, 31)], 1, True),
        # Glasses off, then the lightning, the white flash, and the Azure Striker
        "transform": (rng(1, 32, 53), 10, False),
        # Azure Striker
        "idle": (rng(0, 0, 16), 10, True),
        "attack": (rng(0, 17, 30), 14, False),  # draws, shoots, puts the gun away
        "attackheavy": (rng(0, 34, 39), 14, False),
        "cast": (rng(0, 44, 49), 10, False),
        "block": (rng(1, 0, 8), 12, False),
        "hit": (rng(0, 40, 43), 12, False),
        "die": (rng(1, 23, 30), 8, False),
    }),
}

# Other art copied as is: (source under the asset dir, destination under the mod's resources)
COPIES = [
    ("dialogues/boss_nova.png", "images/portraits/boss_nova.png"),
    ("dialogues/boss_nova_shadowed.png", "images/portraits/boss_nova_shadowed.png"),
    ("dialogues/boss_asimov.png", "images/portraits/boss_asimov.png"),
    ("dialogues/boss_asimov_azure_striker.png", "images/portraits/boss_asimov_azure_striker.png"),
    ("dialogues/boss_asimov_defeated.png", "images/portraits/boss_asimov_defeated.png"),
    ("skills_cut_in/boss_nova.png", "images/cutins/boss_nova.png"),
    ("skills_cut_in/boss_asimov.png", "images/cutins/boss_asimov.png"),
    ("songs/nova_battle.mp3", "audio/nova_battle.mp3"),
    ("songs/nova_dialogue.mp3", "audio/nova_dialogue.mp3"),
    ("songs/asimov_battle.mp3", "audio/asimov_battle.mp3"),
    ("songs/asimov_dialogue.mp3", "audio/asimov_dialogue.mp3"),
]


def build(name, spec, src_dir):
    img, fs = frames(str(src_dir / spec["sheet"]))
    boxes = {(r, f): b for r, f, b in fs}
    used = [boxes[k] for anim in spec["anims"].values() for k in anim[0]]
    cw = max(b[2] - b[0] for b in used)
    ch = max(b[3] - b[1] for b in used)

    ext, subs, anims = [], [], []
    for ai, (anim, (keys, fps, loop)) in enumerate(spec["anims"].items()):
        strip = Image.new("RGBA", (cw, ch * len(keys)), (0, 0, 0, 0))
        for i, key in enumerate(keys):
            b = boxes[key]
            frame = img.crop(b)
            strip.alpha_composite(frame, ((cw - frame.width) // 2, i * ch + ch - frame.height))
        file = f"boss_{name}_{anim}.png"
        strip.save(SPRITES / file)
        print("wrote", file)
        ext.append(f'[ext_resource type="Texture2D" path="res://StsGunvoltCopen/images/sprites/{file}" id="{ai + 1}_{anim}"]')
        entries = []
        for i in range(len(keys)):
            sid = f"AtlasTexture_{anim}{i}"
            subs.append(f'[sub_resource type="AtlasTexture" id="{sid}"]\natlas = ExtResource("{ai + 1}_{anim}")\n'
                        f"region = Rect2(0, {i * ch}, {cw}, {ch})\n")
            entries.append('{\n"duration": 1.0,\n"texture": SubResource("' + sid + '")\n}')
        anims.append('{\n"frames": [' + ", ".join(entries) + f'],\n"loop": {"true" if loop else "false"},\n'
                     f'"name": &"{anim}",\n"speed": {float(fps)}\n}}')

    tres = SCENES / f"boss_{name}_frames.tres"
    tres.write_text(f'[gd_resource type="SpriteFrames" load_steps={len(ext) + len(subs) + 1} format=3]\n\n'
                    + "\n".join(ext) + "\n\n" + "\n".join(subs) + "\n[resource]\nanimations = ["
                    + ", ".join(anims) + "]\n")
    print("wrote", tres.name)

    scale = spec["scale"]
    height = ch * scale
    half = cw * scale // 2
    tscn = SCENES / f"boss_{name}.tscn"
    tscn.write_text(f"""[gd_scene load_steps=3 format=3]

[ext_resource type="SpriteFrames" path="res://StsGunvoltCopen/scenes/boss_{name}_frames.tres" id="1_frames"]
[ext_resource type="Script" path="res://StsGunvoltCopen/scenes/gvc_visuals.gd" id="2_script"]

[node name="Boss{name.capitalize()}" type="Control"]
layout_mode = 3
anchors_preset = 15
anchor_right = 1.0
anchor_bottom = 1.0
grow_horizontal = 2
grow_vertical = 2

[node name="Visuals" type="AnimatedSprite2D" parent="."]
texture_filter = 1
position = Vector2(0, {-height // 2})
scale = Vector2({scale}, {scale})
sprite_frames = ExtResource("1_frames")
animation = &"idle"
autoplay = "idle"
flip_h = true
script = ExtResource("2_script")

[node name="Bounds" type="Control" parent="."]
layout_mode = 1
offset_left = {-half}.0
offset_top = {-height}.0
offset_right = {half}.0
offset_bottom = 0.0
""")
    print("wrote", tscn.name)


def main():
    src = Path(sys.argv[1]) if len(sys.argv) > 1 else Path.home() / "Downloads" / "gunvolt_copen"
    for name, spec in BOSSES.items():
        build(name, spec, src)
    for a, b in COPIES:
        dst = RES / b
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(src / a, dst)
        print("copied", b)


if __name__ == "__main__":
    main()
