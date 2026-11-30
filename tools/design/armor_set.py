"""The shard's armour and shields: leather, studded leather, chainmail, plate and cloth, and 3 shields. Every other
kind turns into the same slot of the nearest kept material. Writes ARMOR-SET.md and
Projects/UOContent/Custom/Combat/ArmorSet.Map.cs.

    python armor_set.py --uo "<UO folder>"

--uo reads tiledata.mul for each piece's slot (layer numbers only).
Rules: bone (and daemon bone) -> studded leather; dragon, stone and wood -> plate; ringmail -> chainmail where
chain has that slot, otherwise studded; helmets other than the leather cap and plate helm -> chain coif.
"""
import argparse
import os
import re
import struct
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import extract_combat as ec  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
ARMOR = os.path.join(REPO, "Projects", "UOContent", "Items", "Armor")
SHIELDS = os.path.join(REPO, "Projects", "UOContent", "Items", "Shields")
OUT_CS = os.path.join(REPO, "Projects", "UOContent", "Custom", "Combat", "ArmorSet.Map.cs")

# Kept pieces: (material, slot) -> class; female versions separately.
KEPT = {
    ("Leather", "Helmet"): "LeatherCap", ("Leather", "Gorget"): "LeatherGorget",
    ("Leather", "Gloves"): "LeatherGloves", ("Leather", "Arms"): "LeatherArms",
    ("Leather", "Legs"): "LeatherLegs", ("Leather", "Chest"): "LeatherChest",
    ("Studded", "Gorget"): "StuddedGorget", ("Studded", "Gloves"): "StuddedGloves",
    ("Studded", "Arms"): "StuddedArms", ("Studded", "Legs"): "StuddedLegs", ("Studded", "Chest"): "StuddedChest",
    ("Chainmail", "Helmet"): "ChainCoif", ("Chainmail", "Legs"): "ChainLegs", ("Chainmail", "Chest"): "ChainChest",
    # chain has no sleeves or gloves of its own: the ringmail ones become chainmail (AR 28, renamed in their classes)
    ("Chainmail", "Arms"): "RingmailArms", ("Chainmail", "Gloves"): "RingmailGloves",
    ("Plate", "Helmet"): "PlateHelm", ("Plate", "Gorget"): "PlateGorget", ("Plate", "Gloves"): "PlateGloves",
    ("Plate", "Arms"): "PlateArms", ("Plate", "Legs"): "PlateLegs", ("Plate", "Chest"): "PlateChest",
}
FEMALE = {("Leather", "Chest"): "FemaleLeatherChest", ("Studded", "Chest"): "FemaleStuddedChest",
          ("Plate", "Chest"): "FemalePlateChest"}
EXTRA_KEPT = {"LeatherShorts", "LeatherSkirt", "LeatherBustierArms", "StuddedBustierArms"}
SHIELDS_KEPT = ("Buckler", "MetalKiteShield", "HeaterShield")  # light, balanced, heavy
MATERIAL_TO = {"Bone": "Studded", "Dragon": "Plate", "Stone": "Plate", "Wood": "Plate", "Ringmail": "Chainmail",
               "Spined": "Leather", "Horned": "Leather", "Barbed": "Leather"}
FALLBACK = {"Chainmail": ["Chainmail", "Studded", "Leather"], "Studded": ["Studded", "Leather"],
            "Plate": ["Plate"], "Leather": ["Leather", "Studded"]}
LAYER_SLOT = {6: "Helmet", 10: "Gorget", 7: "Gloves", 19: "Arms", 24: "Legs", 23: "Legs", 4: "Legs",
              13: "Chest", 22: "Chest", 5: "Chest", 17: "Chest", 2: "Shield"}


def item_layers(uo):
    """{item id: layer} from tiledata.mul (the 'quality' byte of each item is its layer)."""
    data = open(os.path.join(uo, "tiledata.mul"), "rb").read()
    land = 512 * (4 + 32 * 30)
    out = {}
    p, i = land, 0
    while p + 4 + 32 * 41 <= len(data):
        p += 4
        for _ in range(32):
            out[i] = data[p + 9]
            p += 41
            i += 1
    return out


def classes_in(folder):
    out = {}
    for root, _, files in os.walk(folder):
        sub = os.path.relpath(root, folder).split(os.sep)[0]
        for f in files:
            if f.endswith(".cs"):
                text = ec.read(os.path.join(root, f))
                for m in re.finditer(r"class\s+(\w+)\s*:\s*(\w+)", text):
                    body = text[m.end():]
                    nxt = re.search(r"\n\s*(public|internal)?\s*(abstract\s+)?(partial\s+)?class\s+\w+\s*:", body)
                    out[m.group(1)] = (m.group(2), body[: nxt.start()] if nxt else body, sub)
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--uo", required=True)
    a = ap.parse_args()
    layers = item_layers(a.uo)
    classes = {**classes_in(ARMOR), **classes_in(SHIELDS)}

    def chain(cls):
        out = []
        while cls in classes and len(out) < 8:
            out.append(cls)
            cls = classes[cls][0]
        return out

    def find(cls, pattern):
        for c in chain(cls):
            m = re.search(pattern, classes[c][1])
            if m:
                return m.group(1)
        return None

    rows, ar = [], {}
    kept = set(KEPT.values()) | set(FEMALE.values()) | EXTRA_KEPT | set(SHIELDS_KEPT)
    for cls, (parent, body, folder) in sorted(classes.items()):
        if not re.search(r"public\s+" + cls + r"\s*\(", body) or folder in ("Artifacts", "Glasses", "Sets"):
            continue
        if not any(c in ("BaseArmor", "BaseShield") or c.startswith("Base") for c in chain(cls)[1:] + [parent]):
            continue
        item = find(cls, r"base\(\s*(0x[0-9A-Fa-f]+|\d+)")
        if item is None:
            continue
        slot = LAYER_SLOT.get(layers.get(int(item, 0)))
        material = find(cls, r"MaterialType\s*=>\s*ArmorMaterialType\.(\w+)")
        armor_base = find(cls, r"ArmorBase\s*=>\s*(\d+)")
        is_shield = slot == "Shield" or "Shield" in cls or cls == "Buckler"
        ar[cls] = (material or ("Shield" if is_shield else "?"), slot, int(armor_base) if armor_base else None)
        if cls in kept or not slot:
            continue
        if is_shield:
            base = int(armor_base or 0)
            target = "Buckler" if base <= 10 else "MetalKiteShield" if base <= 16 else "HeaterShield"
        else:
            if material in (None, "Cloth"):
                continue  # cloth stays
            want = MATERIAL_TO.get(material, material)
            if slot == "Helmet" and want == "Plate" and int(armor_base or 0) < 40 and material != "Dragon":
                want = "Chainmail"  # close helms, norse helms, bascinets, circlets: the chain tier
            elif slot == "Helmet" and want == "Chainmail":
                want = "Chainmail"
            female = "Female" in cls or "Bustier" in cls or "Skirt" in cls
            target = None
            for m in FALLBACK.get(want, [want]):
                if female and (m, slot) in FEMALE:
                    target = FEMALE[(m, slot)]
                    break
                if (m, slot) in KEPT:
                    target = KEPT[(m, slot)]
                    break
            if target is None and slot == "Helmet":
                target = "LeatherCap"
            if target is None:
                continue
        rows.append((cls, ar[cls][0], slot, ar[cls][2], target, folder))

    cs = ["// Made by tools/design/armor_set.py: old armour and shields -> the shard's own. Edit the script, not this.",
          "namespace Server.Custom.Combat;", "", "public static partial class GearSet", "{",
          "    private static readonly (string Old, string New)[] ArmorReplacements =", "    ["]
    cs += [f'        ("{c}", "{t}"),' for c, _, _, _, t, _ in rows]
    cs += ["    ];", "", "    private static readonly string[] ArmorKept =", "    ["]
    cs += [f'        "{k}",' for k in sorted(kept)]
    cs += ["    ];", "}", ""]
    open(OUT_CS, "w", encoding="utf-8").write("\n".join(cs))

    md = ["# The shard's armour and shields", "", "Made by `tools/design/armor_set.py`.", "",
          "## Kept, with armour value (pre-AOS AR of the piece)", "",
          "| Slot | Leather | Studded | Chain | Plate |", "|---|---|---|---|---|"]
    for slot in ("Helmet", "Gorget", "Gloves", "Arms", "Legs", "Chest"):
        cells = []
        for mat in ("Leather", "Studded", "Chainmail", "Plate"):
            c = KEPT.get((mat, slot))
            cells.append(f"{c} ({ar.get(c, ('', '', '?'))[2]})" if c else "-")
        md.append(f"| {slot} | " + " | ".join(cells) + " |")
    md += ["", "Shields: " + ", ".join(f"{s} ({ar.get(s, ('', '', '?'))[2]})" for s in SHIELDS_KEPT), "",
           "## What becomes what", "", "| Old | Material | Slot | AR | Becomes | From |", "|---|---|---|---|---|---|"]
    md += [f"| {c} | {m} | {s} | {v} | **{t}** | {f} |" for c, m, s, v, t, f in rows]
    open(os.path.join(HERE, "ARMOR-SET.md"), "w", encoding="utf-8").write("\n".join(md) + "\n")
    from collections import Counter
    print(f"{len(rows)} old pieces mapped:", dict(Counter(r[4] for r in rows)))
    print("\n".join(md[4:14]))


if __name__ == "__main__":
    main()
