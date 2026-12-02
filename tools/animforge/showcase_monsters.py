"""A showcase of the 3D monsters, bosses and NPCs, from the built game frames: a picture and an attacking GIF.

    tools/.venv/Scripts/python.exe tools/animforge/showcase_monsters.py [out folder]

Each one: standing, walking and attacking, with what it is in the game. Models not built yet are left out.
"""
import os, sys
from pathlib import Path

from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parent))
from showcase import font, dye, BG, INK, GOLD  # noqa: E402

HERE = Path(__file__).resolve().parent
M = HERE / "models"
Z = 3
CW, CH = 100 * Z, 112 * Z

GROUPS = [
    ("Bosses", [
        ("boss-winter-tyrant-3d", "The Winter Tyrant", None),
        ("boss-crypt-queen-3d", "The Crypt Queen", None),
        ("boss-bone-king-3d", "The Bone King", None),
        ("boss-daemon-prince-3d", "The Daemon Prince", None),
        ("brute-3d", "Grubnak the Warlord", (150, 60, 40)),
        ("brute-3d", "Old Grumbleguts", (90, 140, 60)),
        ("brute-3d", "The Orc Warlord", (150, 30, 30)),
        ("brute-3d", "The Ratman Chieftain", (40, 130, 130)),
    ]),
    ("Monsters", [
        ("orc-3d", "Orcs, lords, captains", None),
        ("ogre-3d", "Ogres, ogre lords", None),
        ("zombie-3d", "Zombies, ghouls", None),
        ("vampire-3d", "Evil mage lords", None),
        ("parasite-3d", "Rotting corpses", None),
        ("pumpkinhulk-3d", "Pumpkin hulk (Halloween)", None),
    ]),
    ("Townsfolk and hirelings", [
        ("guard-3d", "Town guards", None),
        ("paladin-3d", "Paladin hirelings", None),
        ("erika-3d", "Ranger hirelings", None),
        ("brute-3d", "The brute (base)", None),
    ]),
]
ATTACKS = ["attack_onehanded", "attack_unarmed1", "attack_twohanded_down"]


def pick(model, action, d, i):
    p = M / model / action / d
    if not p.exists():
        return None
    files = sorted(os.listdir(p))
    return Image.open(p / files[min(i, len(files)) - 1]).convert("RGBA").crop((22, 0, 122, 112))


def main():
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / "3d" / "showcase"
    out.mkdir(parents=True, exist_ok=True)
    groups = [(g, [m for m in items if (M / m[0]).exists()]) for g, items in GROUPS]
    groups = [(g, items) for g, items in groups if items]
    per_row = 4
    rows = sum((len(items) + per_row - 1) // per_row for _, items in groups)
    W = per_row * CW * 2 + 40
    H = 90 + len(groups) * 50 + rows * (CH + 50) + 40
    pic = Image.new("RGB", (W, H), BG)
    dr = ImageDraw.Draw(pic)
    title, head, small = font(44), font(26), font(20)
    dr.text((20, 16), "Shardwalker - 3D monsters, bosses and townsfolk", font=title, fill=GOLD)
    y = 90
    for g, items in groups:
        dr.text((20, y), g, font=head, fill=INK)
        y += 50
        for k, (model, label, rgb) in enumerate(items):
            x = 20 + (k % per_row) * CW * 2
            if k and k % per_row == 0:
                y += CH + 50
            stand = pick(model, "stand", "downleft", 1)
            atk = next((a for a in (pick(model, act, "downleft", 4) for act in ATTACKS) if a), stand)
            for j, im in enumerate((stand, atk)):
                if im is None:
                    continue
                im = dye(im, rgb) if rgb else im
                c = im.resize((CW, CH), Image.NEAREST)
                pic.paste(c, (x + j * (CW - 60), y), c)
            dr.text((x + 10, y + CH + 6), label, font=small, fill=INK)
        y += CH + 50
    dr.text((20, H - 34), "Rigged 3D characters (Scenario and Mixamo) rendered to pixel sprites for the ClassicUO client.",
            font=small, fill=(150, 150, 160))
    pic.save(out / "shardwalker-3d-monsters.png")

    # every one attacking, as a GIF
    allm = [m for _, items in groups for m in items]
    cols = 6
    rows_g = (len(allm) + cols - 1) // cols
    frames = []
    for i in range(1, 8):
        g = Image.new("RGB", (cols * CW, rows_g * CH), BG)
        for k, (model, label, rgb) in enumerate(allm):
            act = next((a for a in ATTACKS if (M / model / a).exists()), "walk_unarmed")
            im = pick(model, act, "down", i)
            if im is None:
                continue
            im = dye(im, rgb) if rgb else im
            c = im.resize((CW, CH), Image.NEAREST)
            g.paste(c, ((k % cols) * CW, (k // cols) * CH), c)
        frames.append(g)
    frames[0].save(out / "shardwalker-3d-monsters.gif", save_all=True, append_images=frames[1:], duration=120, loop=0)
    print("wrote", out / "shardwalker-3d-monsters.png", "and", out / "shardwalker-3d-monsters.gif")


if __name__ == "__main__":
    main()
