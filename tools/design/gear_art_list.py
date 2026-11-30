"""The art still needed for the shard's own gear (the 12 weapons, the kept armour and the 3 shields):
writes tools/worldart/GEAR-ART-LIST.md for the helper.

    python gear_art_list.py --uo "<UO folder>"

Per piece: the item as it lies on the ground / in a pack (object art, both facings) and its paperdoll pictures
(interface art: male 50000 + animation number, female 60000 + it). --uo reads tiledata.mul for the animation
numbers and gumpartLegacyMUL/gump files only to see which paperdoll pictures exist (no art is copied).
Already drawn pieces (a PNG in tools/worldart/static or tools/shardpack/gumps) are marked done.
"""
import argparse
import os
import re
import struct

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
ITEMS = os.path.join(REPO, "Projects", "UOContent", "Items")
STATIC = os.path.join(REPO, "tools", "worldart", "static")
GUMPS = os.path.join(REPO, "tools", "shardpack", "gumps")
OUT = os.path.join(REPO, "tools", "worldart", "GEAR-ART-LIST.md")

GROUPS = [
    ("Weapons: Swords", ["Katana", "Broadsword", "DoubleAxe"]),
    ("Weapons: Macing", ["QuarterStaff", "Mace", "WarHammer"]),
    ("Weapons: Fencing", ["Dagger", "Kryss", "Spear"]),
    ("Weapons: Archery", ["Bow", "Crossbow", "HeavyCrossbow"]),
    ("Armour: Leather", ["LeatherCap", "LeatherGorget", "LeatherGloves", "LeatherArms", "LeatherLegs", "LeatherChest",
                         "FemaleLeatherChest", "LeatherBustierArms", "LeatherShorts", "LeatherSkirt"]),
    ("Armour: Studded leather", ["StuddedGorget", "StuddedGloves", "StuddedArms", "StuddedLegs", "StuddedChest",
                                 "FemaleStuddedChest", "StuddedBustierArms"]),
    ("Armour: Chainmail", ["ChainCoif", "RingmailGloves", "RingmailArms", "ChainLegs", "ChainChest"]),
    ("Armour: Plate", ["PlateHelm", "PlateGorget", "PlateGloves", "PlateArms", "PlateLegs", "PlateChest",
                       "FemalePlateChest"]),
    ("Shields", ["Buckler", "MetalKiteShield", "HeaterShield"]),
]
NAMES = {"RingmailGloves": "chainmail gloves", "RingmailArms": "chainmail sleeves"}


def class_source(cls):
    for root, _, files in os.walk(ITEMS):
        if cls + ".cs" in files:
            return open(os.path.join(root, cls + ".cs"), encoding="utf-8", errors="replace").read()
    for root, _, files in os.walk(ITEMS):
        for f in files:
            if f.endswith(".cs"):
                text = open(os.path.join(root, f), encoding="utf-8", errors="replace").read()
                if re.search(r"class\s+" + cls + r"\b", text):
                    return text
    return ""


def item_ids(cls):
    text = class_source(cls)
    ids = []
    m = re.search(r"\[Flippable\(([^)]*)\)\]", text)
    if m:
        ids += [int(x, 0) for x in re.findall(r"0x[0-9A-Fa-f]+|\d+", m.group(1))]
    m = re.search(r"public\s+" + cls + r"\s*\([^)]*\)\s*:\s*base\(\s*(0x[0-9A-Fa-f]+|\d+)", text)
    if m and int(m.group(1), 0) not in ids:
        ids.insert(0, int(m.group(1), 0))
    return ids


def tiledata_anims(uo):
    data = open(os.path.join(uo, "tiledata.mul"), "rb").read()
    p, i, out = 512 * (4 + 32 * 30), 0, {}
    while p + 4 + 32 * 41 <= len(data):
        p += 4
        for _ in range(32):
            out[i] = struct.unpack_from("<H", data, p + 14)[0]
            p += 41
            i += 1
    return out


def done_static(i):
    return os.path.exists(os.path.join(STATIC, f"0x{i:04X}.png"))


def done_gump(i):
    return os.path.exists(os.path.join(GUMPS, f"0x{i:04X}.png"))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--uo", required=True)
    a = ap.parse_args()
    anims = tiledata_anims(a.uo)
    md = ["# Gear art list: the shard's own weapons, armour and shields", "",
          "The game now has 12 weapons, 4 armour types (leather, studded leather, chainmail, plate) and 3 shields",
          "(see `tools/design/WEAPON-SET.md` and `ARMOR-SET.md`). This list replaces the weapon and armour parts of",
          "round 14 in GAME-ART-LIST.md: **only these pieces need drawing**; everything else turns into one of them.",
          "",
          "For each piece:",
          "- **Ground / pack**: object art in `tools/worldart/static/0xNNNN.png`, one per facing (the item turned",
          "  the other way). Same size as the original, hard alpha, the shard's palette.",
          "- **Paperdoll**: interface art in `tools/shardpack/gumps/0xNNNN.png`: how it looks worn on the paperdoll,",
          "  male and female versions. Draw them with the ground picture so they match.",
          "- A whole set (all leather pieces, all plate) should read as one set: same colours, trim and rivets.",
          "- Weapons are also shown in the character's hand in the world (held-weapon animation); that comes later,",
          "  with the class models.", ""]
    total = todo = 0
    for title, classes in GROUPS:
        md += [f"## {title}", "", "| Piece | Ground / pack (both facings) | Paperdoll male | Paperdoll female |",
               "|---|---|---|---|"]
        for cls in classes:
            ids = item_ids(cls)
            anim = anims.get(ids[0], 0) if ids else 0
            male, female = (50000 + anim, 60000 + anim) if anim else (None, None)
            cells = []
            for i in ids:
                total += 1
                todo += not done_static(i)
                cells.append(f"0x{i:04X}" + (" done" if done_static(i) else ""))
            gm = gf = "-"
            if male:
                total += 2
                todo += (not done_gump(male)) + (not done_gump(female))
                gm = f"0x{male:04X} ({male})" + (" done" if done_gump(male) else "")
                gf = f"0x{female:04X} ({female})" + (" done" if done_gump(female) else "")
            name = NAMES.get(cls, re.sub(r"(?<!^)(?=[A-Z])", " ", cls).lower())
            md.append(f"| {name} (`{cls}`) | {', '.join(cells)} | {gm} | {gf} |")
        md.append("")
    md.insert(4, f"**{todo} of {total} pictures to draw** ({total - todo} already done).")
    md.insert(5, "")
    open(OUT, "w", encoding="utf-8").write("\n".join(md) + "\n")
    print(f"{OUT}: {todo} of {total} to draw")


if __name__ == "__main__":
    main()
