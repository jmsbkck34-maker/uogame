"""The shard's 12 weapons: which old weapon becomes which. Writes WEAPON-SET.md (the table, for people) and
Projects/UOContent/Custom/Combat/WeaponSet.Map.cs (the same table, for the server).

    python weapon_set.py

Rule: same skill; two-handed -> the skill's two-handed weapon; one-handed -> fast or balanced by speed.
Tools (hatchet, pickaxe, knives, crook, wand) and artifacts are left alone.
"""
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import extract_combat as ec  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
OUT_CS = os.path.join(REPO, "Projects", "UOContent", "Custom", "Combat", "WeaponSet.Map.cs")

KEPT = {
    "Swords": ("Katana", "Broadsword", "DoubleAxe"),
    "Macing": ("QuarterStaff", "Mace", "WarHammer"),
    "Fencing": ("Dagger", "Kryss", "Spear"),
    "Archery": ("Bow", "Crossbow", "HeavyCrossbow"),
}
TOOLS = {"Hatchet", "Pickaxe", "SkinningKnife", "ButcherKnife", "Cleaver", "ShepherdsCrook", "MagicWand",
         "FireworksWand"}


def main():
    classes = {}
    for root, _, files in os.walk(ec.WEAPONS):
        folder = os.path.relpath(root, ec.WEAPONS).split(os.sep)[0]
        for f in files:
            if f.endswith(".cs"):
                text = ec.read(os.path.join(root, f))
                for m in re.finditer(r"class\s+(\w+)\s*:\s*(\w+)", text):
                    classes[m.group(1)] = (m.group(2), text, folder)

    def chain(cls):
        out = []
        while cls in classes and len(out) < 8:
            out.append(cls)
            cls = classes[cls][0]
        return out, cls

    def prop(cls, name):
        for c in chain(cls)[0]:
            m = re.search(name + r"\s*=>\s*(-?\d+)", classes[c][1])
            if m:
                return int(m.group(1))
        return None

    def anim(cls):
        for c in chain(cls)[0]:
            m = re.search(r"DefAnimation\s*=>\s*WeaponAnimation\.(\w+)", classes[c][1])
            if m:
                return m.group(1)
        return ec.BASES.get(chain(cls)[1], (None, None, ""))[2]

    def skill(cls):
        for c in chain(cls)[0]:
            m = re.search(r"DefSkill\s*=>\s*SkillName\.(\w+)", classes[c][1])
            if m:
                return m.group(1)
        return ec.BASES.get(chain(cls)[1], (None,))[0]

    kept = {k for v in KEPT.values() for k in v}
    rows = []
    for cls, (parent, text, folder) in sorted(classes.items()):
        if cls.startswith("Base") or cls in kept or cls in TOOLS or folder in ("Abilities", "Artifacts"):
            continue
        if re.search(r"abstract\s+(partial\s+)?class\s+" + cls + r"\b", text) or \
                not re.search(r"public\s+" + cls + r"\s*\(", text):
            continue  # abstract, or not an item at all (helper classes inside weapon files)
        sk = skill(cls)
        if not sk or not any(c in ec.BASES for c in chain(cls)[0]):
            continue  # not descended from a weapon base class
        a = anim(cls) or ""
        base = next(c for c in chain(cls)[0] if c in ec.BASES)
        two = "2H" in a or sk == "Archery" or base in ("BaseStaff", "BasePoleArm", "BaseAxe") and "1H" not in a
        speed = prop(cls, "OldSpeed") or prop(cls, "AosSpeed") or 0
        if sk == "Throwing":
            target = "Dagger"
        elif sk == "Archery":
            target = ("HeavyCrossbow" if "Heavy" in cls else "Crossbow") if "Crossbow" in cls or "Crossbow" in \
                ",".join(chain(cls)[0]) else "Bow"
        elif sk not in KEPT:
            continue
        elif sk == "Macing":
            target = "QuarterStaff" if base == "BaseStaff" or "Staff" in cls else ("WarHammer" if two else "Mace")
        else:
            fast, bal, heavy = KEPT[sk]
            target = heavy if two else (fast if speed >= (45 if sk == "Swords" else 55) else bal)
        rows.append((cls, sk, "2H" if two else "1H", speed, target, folder))

    os.makedirs(os.path.dirname(OUT_CS), exist_ok=True)
    cs = ["// Made by tools/design/weapon_set.py: old weapon -> one of the shard's 12. Edit the script, not this file.",
          "namespace Server.Custom.Combat;", "", "public static partial class GearSet", "{",
          "    private static readonly (string Old, string New)[] WeaponReplacements =", "    ["]
    cs += [f'        ("{c}", "{t}"),' for c, _, _, _, t, _ in rows]
    cs += ["    ];", "", "    private static readonly string[] WeaponKept =", "    ["]
    cs += [f'        "{k}",' for k in sorted(kept)]
    cs += ["    ];", "}", ""]
    open(OUT_CS, "w", encoding="utf-8").write("\n".join(cs))

    md = ["# The shard's 12 weapons", "", "Made by `tools/design/weapon_set.py`. Every other weapon turns into one of",
          "these (same material, quality, magic and colour). Tools and artifacts stay as they are.", "",
          "| Skill | Fast | Balanced | Two-handed |", "|---|---|---|---|"]
    md += [f"| {s} | {a} | {b} | {c} |" for s, (a, b, c) in KEPT.items()]
    md += ["", "## What becomes what", "", "| Old weapon | Skill | Hands | Speed | Becomes | From |", "|---|---|---|---|---|---|"]
    md += [f"| {c} | {s} | {h} | {sp} | **{t}** | {f} |" for c, s, h, sp, t, f in rows]
    open(os.path.join(HERE, "WEAPON-SET.md"), "w", encoding="utf-8").write("\n".join(md) + "\n")
    from collections import Counter
    print(f"{len(rows)} old weapons mapped onto 12:", dict(Counter(r[4] for r in rows)))


if __name__ == "__main__":
    main()
