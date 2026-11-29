"""Builds GAME-ART-LIST.md: the art left after the world and buildings lists, in the order to draw it:
spell effects, then the interface, then gear and items.

    python gamelists.py --uo "C:\\Program Files (x86)\\Electronic Arts\\Ultima Online Classic"

It reads the shard's own code (which effects, windows and items the game really uses) and the player's own
UO files only for names, animation frames and which pieces exist. Nothing from the UO files is copied: the
list holds only ID numbers and short names. Pieces already drawn are left out.
"""
import argparse
import collections
import glob
import os
import re
import struct

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
CONTENT = os.path.join(REPO, "Projects", "UOContent")
CLIENT = os.path.abspath(os.path.join(REPO, "..", "uo-shard-client", "classicuo-src", "src", "ClassicUO.Client"))
OUT = os.path.join(HERE, "GAME-ART-LIST.md")

from worldart import uop_hash  # noqa: E402


def uop_entries(path, pattern, ids):
    """{id: (data offset, size)} for the ids present in a UOP file (pattern formats the inner file name)."""
    data = open(path, "rb").read()
    table = {}
    nxt = struct.unpack_from("<q", data, 12)[0]
    while nxt:
        count, nxt2 = struct.unpack_from("<iq", data, nxt)
        p = nxt + 12
        for _ in range(count):
            off, hl, cl, dl, h = struct.unpack_from("<qiiiQ", data, p)
            p += 34
            if off:
                table[h] = (off + hl, dl)
        nxt = nxt2
    found = {}
    for i in ids:
        e = table.get(uop_hash(pattern.format(i)))
        if e:
            found[i] = e
    return found, data


def read_tiledata(uo):
    """Static names, flags and animation numbers from tiledata.mul (new format)."""
    d = open(os.path.join(uo, "tiledata.mul"), "rb").read()
    land = 512 * (4 + 32 * 30)
    statics = {}
    pos = land
    sid = 0
    while pos + 4 + 32 * 41 <= len(d):
        pos += 4
        for _ in range(32):
            flags = struct.unpack_from("<Q", d, pos)[0]
            anim = struct.unpack_from("<H", d, pos + 14)[0]
            name = d[pos + 21:pos + 41].split(b"\0")[0].decode("latin-1").strip()
            statics[sid] = (name, flags, anim)
            pos += 41
            sid += 1
    return statics


def read_animdata(uo):
    """{base id: [frame ids]} for animated art."""
    d = open(os.path.join(uo, "animdata.mul"), "rb").read()
    block = 4 + 8 * 68
    frames = {}
    for b in range(len(d) // block):
        for e in range(8):
            o = b * block + 4 + e * 68
            count = d[o + 65]
            if count:
                offs = struct.unpack_from("64b", d, o)
                base = b * 8 + e
                frames[base] = sorted({base + offs[i] for i in range(min(count, 64))})
    return frames


def drawn(folder):
    path = os.path.join(HERE, "..", folder) if folder.startswith("shardpack") else os.path.join(HERE, folder)
    if not os.path.isdir(path):
        return set()
    return {int(f[2:6], 16) for f in os.listdir(path) if re.match(r"^0x[0-9A-Fa-f]{4}\.png$", f)}


def cs_files(*parts):
    return glob.glob(os.path.join(CONTENT, *parts, "**", "*.cs"), recursive=True)


def ranges(ids):
    ids = sorted(ids)
    out = []
    start = prev = None
    for i in ids:
        if start is None:
            start = prev = i
        elif i == prev + 1:
            prev = i
        else:
            out.append((start, prev))
            start = prev = i
    if start is not None:
        out.append((start, prev))
    return ", ".join(f"0x{a:04X}" if a == b else f"0x{a:04X}-0x{b:04X}" for a, b in out)


# ---------------------------------------------------------------------- spells

EFFECT_CALL = re.compile(
    r"(?:FixedParticles|FixedEffect|MovingParticles|MovingEffect|SendLocationParticles|SendLocationEffect|"
    r"SendMovingEffect|SendMovingParticles|PlaceEffect)\s*\(([^;]*?)\)\s*;", re.S)
HEX = re.compile(r"\b0x([0-9A-Fa-f]{3,4})\b")
MAGERY = ["First", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh", "Eighth", "Base"]
LATER_SCHOOLS = ["Necromancy", "Chivalry", "Bushido", "Ninjitsu", "Spellweaving", "Mysticism", "Mastery", "SkillMasteries"]


def effect_ids(files):
    counts = collections.Counter()
    for f in files:
        src = open(f, encoding="utf-8", errors="ignore").read()
        for m in EFFECT_CALL.finditer(src):
            for h in HEX.findall(m.group(1)):
                v = int(h, 16)
                if 0x0900 <= v <= 0x3FFF:
                    counts[v] += 1
                    break
    return counts


def field_ids():
    ids = set()
    for f in glob.glob(os.path.join(CONTENT, "Spells", "*", "*.cs")):
        if "Field" in os.path.basename(f) or "Wall" in os.path.basename(f):
            src = open(f, encoding="utf-8", errors="ignore").read()
            ids |= {int(h, 16) for h in re.findall(r"\b0x(3[89A-F][0-9A-Fa-f]{2}|00[0-9A-Fa-f]{2})\b", src)}
    return {i for i in ids if i >= 0x3800 or i == 0x0080}


# ---------------------------------------------------------------------- interface

def gump_refs():
    """Gump ids referenced by the server's windows and the client's own windows, with who uses them."""
    refs = collections.defaultdict(set)
    server = cs_files("Custom") + cs_files("Gumps") + cs_files("Engines")
    pats = [
        (re.compile(r"AddBackground\(\s*[^,]+,[^,]+,[^,]+,[^,]+,\s*(0x[0-9A-Fa-f]+|\d+)"), 9),
        (re.compile(r"AddButton\(\s*[^,]+,[^,]+,\s*(0x[0-9A-Fa-f]+|\d+)\s*,\s*(0x[0-9A-Fa-f]+|\d+)"), 1),
        (re.compile(r"AddImage\(\s*[^,]+,[^,]+,\s*(0x[0-9A-Fa-f]+|\d+)"), 1),
        (re.compile(r"AddImageTiled\(\s*[^,]+,[^,]+,[^,]+,[^,]+,\s*(0x[0-9A-Fa-f]+|\d+)"), 1),
        (re.compile(r"Add(?:Check|Radio)\(\s*[^,]+,[^,]+,\s*(0x[0-9A-Fa-f]+|\d+)\s*,\s*(0x[0-9A-Fa-f]+|\d+)"), 1),
    ]
    for f in server:
        src = open(f, encoding="utf-8", errors="ignore").read()
        who = "server: " + os.path.splitext(os.path.basename(f))[0]
        for pat, span in pats:
            for m in pat.finditer(src):
                for g in m.groups():
                    v = int(g, 0)
                    for i in range(v, v + span):
                        refs[i].add(who)

    cpats = [
        (re.compile(r"new\s+ResizePic\(\s*(0x[0-9A-Fa-f]+|\d+)"), 9),
        (re.compile(r"new\s+GumpPic(?:Tiled)?\(\s*[^,()]+,[^,()]+,\s*(0x[0-9A-Fa-f]+|\d+)"), 1),
        (re.compile(r"new\s+GumpPicTiled\(\s*[^,()]+,[^,()]+,[^,()]+,[^,()]+,\s*(0x[0-9A-Fa-f]+|\d+)"), 1),
        (re.compile(r"new\s+Button\(\s*[^,()]+,\s*(0x[0-9A-Fa-f]+|\d+)\s*,\s*(0x[0-9A-Fa-f]+|\d+)(?:\s*,\s*(0x[0-9A-Fa-f]+|\d+))?"), 1),
        (re.compile(r"new\s+Checkbox\(\s*(0x[0-9A-Fa-f]+|\d+)\s*,\s*(0x[0-9A-Fa-f]+|\d+)"), 1),
        (re.compile(r"new\s+HSliderBar\([^)]*?(0x[0-9A-Fa-f]{3,4})"), 1),
    ]
    for f in glob.glob(os.path.join(CLIENT, "Game", "UI", "**", "*.cs"), recursive=True):
        src = open(f, encoding="utf-8", errors="ignore").read()
        who = "client: " + os.path.splitext(os.path.basename(f))[0]
        for pat, span in cpats:
            for m in pat.finditer(src):
                for g in m.groups():
                    if not g:
                        continue
                    v = int(g, 0)
                    for i in range(v, v + span):
                        refs[i].add(who)
    return refs


# ---------------------------------------------------------------------- items

GEAR_DIRS = ("Weapons", "Armor", "Shields", "Clothing", "Jewels", "Talismans")
SKIP_DIRS = ("Addons", "Construction", "Decoration", "Multis", "Deeds", "Boats", "Doors")


def item_ids():
    """{item id: folder} from the item classes (base(0x..), ItemID = 0x.., [Flippable(...)])."""
    found = {}
    for f in cs_files("Items"):
        rel = os.path.relpath(f, os.path.join(CONTENT, "Items")).split(os.sep)
        top = rel[0]
        if top in SKIP_DIRS:
            continue
        src = open(f, encoding="utf-8", errors="ignore").read()
        ids = set()
        for m in re.finditer(r":\s*base\(\s*(0x[0-9A-Fa-f]{3,4})", src):
            ids.add(int(m.group(1), 16))
        for m in re.finditer(r"ItemID\s*=\s*(0x[0-9A-Fa-f]{3,4})", src):
            ids.add(int(m.group(1), 16))
        for m in re.finditer(r"\[Flippable\(([^)]*)\)\]", src):
            ids |= {int(h, 16) for h in HEX.findall(m.group(1))}
        for i in ids:
            found.setdefault(i, top)
    return found


GROUP_NAMES = {
    "Weapons": "weapons", "Armor": "armor", "Shields": "shields", "Clothing": "clothing", "Jewels": "jewelry",
    "Talismans": "talismans", "Resources": "resources (ore, logs, cloth, hides)", "Food": "food and drink",
    "Skill Items": "tools and skill items", "Containers": "bags, boxes and chests", "Books": "books",
    "Misc": "other carried items", "Special": "special and rare items", "Spells": "spell scrolls and runes",
    "Potions": "potions", "Reagents": "reagents",
}


def main(uo):
    tiles = read_tiledata(uo)
    anim = read_animdata(uo)
    have_static = drawn("static")
    have_gump = drawn(os.path.join("shardpack", "gumps"))

    def name(i):
        n = tiles.get(i, ("",))[0]
        return n or f"piece 0x{i:04X}"

    def frames_of(i):
        return anim.get(i, [i])

    lines = []
    w = lines.append
    w("# Game art: spells, interface, gear and items")
    w("")
    w("The third art list, after the world list and the buildings list. Same rules and the same check: "
      "`python worldart.py check` (add `--uo \"<your UO folder>\"` to compare sizes with the originals).")
    w("")
    w("- **object** pieces go in `tools/worldart/static/0xNNNN.png` (hard alpha, same size as the original).")
    w("- **interface** pieces go in `tools/shardpack/gumps/0xNNNN.png` (same size as the original; soft edges are fine).")
    w("- Animated effects list **every frame**: draw the whole sequence so it plays smoothly. Frames run in ID order.")
    w("- Effects are drawn on black in the original files and shown glowing; draw them on a transparent background, "
      "bright and readable over any ground.")
    w("- Keep the shard's look: the same palette and lighting as the world and buildings.")
    w("")
    w("Pieces already drawn in earlier rounds are left out. This file is made by `gamelists.py`; run it again "
      "after big changes.")
    w("")

    # ---------------- Round 10 and 11: spell effects
    magery_files = [f for s in MAGERY for f in glob.glob(os.path.join(CONTENT, "Spells", s, "*.cs"))]
    later_files = [f for s in LATER_SCHOOLS for f in glob.glob(os.path.join(CONTENT, "Spells", s, "**", "*.cs"), recursive=True)]
    other_files = [f for f in glob.glob(os.path.join(CONTENT, "**", "*.cs"), recursive=True)
                   if os.sep + "Spells" + os.sep not in f]
    magery = effect_ids(magery_files)
    other = effect_ids(other_files)
    later = effect_ids(later_files)

    def effect_rows(counts, exclude=()):
        rows = []
        for base, n in counts.most_common():
            if base in exclude:
                continue
            fr = [x for x in frames_of(base) if x not in have_static]
            if fr:
                rows.append((name(base), "object", len(fr), n, ranges(fr), base))
        return rows

    r10 = effect_rows(magery)
    fields = sorted(i for i in field_ids() if i not in have_static)
    field_frames = sorted({x for i in fields for x in frames_of(i) if x not in have_static})
    spell_bases = {row[5] for row in r10}
    # Later spell schools (Necromancy, Chivalry...) are past this era: left out. 0x3FFF is an invisible placeholder.
    r11 = effect_rows(other, exclude=spell_bases | {0x3FFF})

    total10 = sum(r[2] for r in r10) + len(field_frames)
    w(f"## Round 10: {total10} pieces (spell effects: the Magery spells, their fields and the lightning bolt)")
    w("")
    w("Every effect the eight circles of Magery use, most used first. Fireball, explosion, magic arrow, energy "
      "bolt, the sparkles and flashes of heals, cures and blessings, the poison and paralyze glows, the fizzle "
      "puff, and the field walls (fire, poison, energy, paralyze).")
    w("")
    w("| Group | Type | Pieces | Uses in the code | Art IDs |")
    w("|---|---|---|---|---|")
    for nm, kind, pieces, uses, ids, _ in r10:
        w(f"| {nm} effect | {kind} | {pieces} | {uses} | {ids} |")
    if field_frames:
        w(f"| spell field walls | object | {len(field_frames)} | fields | {ranges(field_frames)} |")
    lightning = [i for i in range(0x4E20, 0x4E2A) if i not in have_gump]
    if lightning:
        w(f"| lightning bolt | interface | {len(lightning)} | Lightning spell, storms | {ranges(lightning)} |")
    w("")

    total11 = sum(r[2] for r in r11)
    w(f"## Round 11: {total11} pieces (other effects: monster breath and abilities, potions, traps, quests)")
    w("")
    w("Effects used outside Magery: dragon fire breath, explosion potions, traps, boss abilities, the shard's quest "
      "and talisman effects.")
    w("")
    w("| Group | Type | Pieces | Uses in the code | Art IDs |")
    w("|---|---|---|---|---|")
    for nm, kind, pieces, uses, ids, _ in r11:
        w(f"| {nm} effect | {kind} | {pieces} | {uses} | {ids} |")
    w("")

    # ---------------- Round 12 and 13: interface
    refs = gump_refs()
    gump_path = os.path.join(uo, "gumpartLegacyMUL.uop")
    exists, _ = uop_entries(gump_path, "build/gumpartlegacymul/{:08d}.tga", list(refs.keys()))
    by_owner = collections.defaultdict(set)
    for gid, owners in refs.items():
        if gid in exists and gid not in have_gump:
            client = sorted(o for o in owners if o.startswith("client"))
            by_owner[(client or sorted(owners))[0]].add(gid)

    core = ("Paperdoll", "StatusGump", "Container", "Spellbook", "Skill", "Journal", "Option", "Login", "CharacterList",
            "Healthbar", "TopBar", "Buff", "Macro", "Party", "Trade", "WorldMap", "MiniMap", "Gump.cs", "Menu", "Button",
            "Scroll", "Popup", "Context")
    r12 = {o: ids for o, ids in by_owner.items() if o.startswith("client") and any(k.lower() in o.lower() for k in core)}
    r13 = {o: ids for o, ids in by_owner.items() if o not in r12}

    def gump_rows(groups):
        rows = sorted(groups.items(), key=lambda kv: -len(kv[1]))
        return [(o.split(": ", 1)[1], len(ids), ranges(ids), "client" if o.startswith("client") else "server")
                for o, ids in rows]

    rows12, rows13 = gump_rows(r12), gump_rows(r13)
    w(f"## Round 12: {sum(r[1] for r in rows12)} pieces (interface: the windows you always see)")
    w("")
    w("The client's main windows: status bar and health bars, paperdoll, backpack and containers, spellbook, skills, "
      "journal, the top menu, options, login and character select, and the buttons and scrollbars they share. "
      "Groups are named after the window that uses them.")
    w("")
    w("| Group | Type | Pieces | Used by | Art IDs |")
    w("|---|---|---|---|---|")
    for nm, n, ids, side in rows12:
        w(f"| {nm} | interface | {n} | {side} | {ids} |")
    w("")
    w(f"## Round 13: {sum(r[1] for r in rows13)} pieces (interface: everything else)")
    w("")
    w("The other client windows and every server window (the shard's own windows, vendors, quests, houses, "
      "boats and the rest): their backgrounds, frames, buttons and pictures.")
    w("")
    w("| Group | Type | Pieces | Used by | Art IDs |")
    w("|---|---|---|---|---|")
    for nm, n, ids, side in rows13:
        w(f"| {nm} | interface | {n} | {side} | {ids} |")
    w("")

    # ---------------- Round 14 and 15: gear and items
    items = item_ids()
    gear = collections.defaultdict(set)
    rest = collections.defaultdict(set)
    paper = collections.defaultdict(set)
    for i, top in items.items():
        if i not in tiles or not tiles[i][0] or i in have_static or i == 0x3FFF:
            continue
        flags, a = tiles[i][1], tiles[i][2]
        wearable = bool(flags & 0x00400000)
        target = gear if (top in GEAR_DIRS or wearable) else rest
        group = top if top in GEAR_DIRS else ("Clothing" if wearable and top not in GEAR_DIRS else top)
        target[group].add(i)
        if wearable and a:
            paper[group] |= {50000 + a, 60000 + a}

    pexists, _ = uop_entries(gump_path, "build/gumpartlegacymul/{:08d}.tga", [g for s in paper.values() for g in s])
    for g in paper:
        paper[g] = {x for x in paper[g] if x in pexists and x not in have_gump and x <= 0xFFFF}

    n14 = sum(len(v) for v in gear.values()) + sum(len(v) for v in paper.values())
    w(f"## Round 14: {n14} pieces (gear: weapons, armor, shields, clothing, jewelry, and how they look on the paperdoll)")
    w("")
    w("Each item as it lies on the ground or in your pack (object), and its picture on the paperdoll (interface: "
      "male 50000+, female 60000+). Draw an item and its paperdoll pictures together so they match. Flipped "
      "versions (the same item turned) are listed too.")
    w("")
    w("| Group | Type | Pieces | Kind | Art IDs |")
    w("|---|---|---|---|---|")
    for g in sorted(gear, key=lambda k: -len(gear[k])):
        w(f"| {GROUP_NAMES.get(g, g.lower())} | object | {len(gear[g])} | items | {ranges(gear[g])} |")
    for g in sorted(paper, key=lambda k: -len(paper[k])):
        if paper[g]:
            w(f"| {GROUP_NAMES.get(g, g.lower())} on the paperdoll | interface | {len(paper[g])} | paperdoll | {ranges(paper[g])} |")
    w("")

    n15 = sum(len(v) for v in rest.values())
    w(f"## Round 15: {n15} pieces (items: everything else you carry)")
    w("")
    w("Resources, reagents, potions, food, tools, bags and chests, books, scrolls, gems and the rest.")
    w("")
    w("| Group | Type | Pieces | Kind | Art IDs |")
    w("|---|---|---|---|---|")
    for g in sorted(rest, key=lambda k: -len(rest[k])):
        w(f"| {GROUP_NAMES.get(g, g.lower())} | object | {len(rest[g])} | items | {ranges(rest[g])} |")
    w("")

    open(OUT, "w", encoding="utf-8").write("\n".join(lines))
    print(f"Wrote {OUT}: round 10 {total10}, round 11 {total11}, round 12 {sum(r[1] for r in rows12)}, "
          f"round 13 {sum(r[1] for r in rows13)}, round 14 {n14}, round 15 {n15} pieces")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--uo", required=True, help="your UO install folder (read only, for names and frames)")
    main(ap.parse_args().uo)
