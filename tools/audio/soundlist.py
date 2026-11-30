"""Which sounds the game uses, most heard first: writes tools/audio/SOUND-LIST.md and sound-list.json.

    python soundlist.py [--uo "<UO folder>"]

Usage comes from the code: the server (PlaySound / Effects.PlaySound / weapon hit and miss sounds / creature
BaseSoundID, each creature voice being a family of 5: idle, notice, attack, hurt, death) and our client
(footsteps, clicks, page turns). --uo reads the official sound archive's NAMES and lengths only, as labels, so
whoever makes a replacement knows what the sound is and roughly how long. No sound data is copied.

Rounds:
  A  everyday: footsteps, combat (swings, hits, misses), clicks, doors, drops, potions, bandages
  B  magic and skills: spells, crafting, gathering, skill sounds
  C  creature voices: one row per family of 5
  E  everything else the code plays
"""
import argparse
import json
import os
import re
import struct
from collections import defaultdict

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
SERVER = os.path.join(REPO, "Projects")
CLIENT = os.path.join(os.path.dirname(REPO), "uo-shard-client", "classicuo-src", "src", "ClassicUO.Client")

NUM = r"(0x[0-9A-Fa-f]+|\d+)"
PATTERNS = [
    re.compile(r"PlaySound\(\s*" + NUM + r"\s*[,)]"),                      # m.PlaySound(0x1F7)
    re.compile(r"PlaySound\([^;()]*?,\s*" + NUM + r"\s*\)"),               # Effects.PlaySound(loc, map, 0x29)
    re.compile(r"(?:Hit|Miss)Sound\s*=>\s*" + NUM),                        # weapons: DefHitSound => 0x23B
    re.compile(r"\bSound(?:ID)?\s*(?:=>|=)\s*" + NUM + r"\s*;"),            # Sound => 0x1E9;
]
BASE = re.compile(r"BaseSoundID\s*(?:=>|=)\s*" + NUM)
CLASS = re.compile(r"class\s+(\w+)")

# Sounds our client plays by itself.
CLIENT_SOUNDS = {0x12B: "footstep (walking)", 0x12C: "footstep (walking, other foot)",
                 0x129: "hoofstep (riding)", 0x12A: "hoofstep (riding, other foot)",
                 0x51: "click / pick up / drop", 0x55: "book page turn"}

EVERYDAY = re.compile(r"Weapons|Armor|Items[\\/](Misc|Containers|Food|Skill Items|Resources|Construction)|"
                      r"Doors|Potion|Bandage|Gold|Corpse|Combat", re.I)
MAGIC_SKILLS = re.compile(r"Spells|Skills|Harvest|Craft|Magic|Talisman|Necro|Chivalry|Bushido|Ninjitsu", re.I)


def num(s):
    return int(s, 16) if s.lower().startswith("0x") else int(s)


def scan_server():
    uses = defaultdict(lambda: {"count": 0, "files": set(), "round": "E"})
    families = defaultdict(set)  # base sound -> creature names
    for root, _, files in os.walk(SERVER):
        if "Tests" in root or "obj" in root.split(os.sep) or "bin" in root.split(os.sep):
            continue
        for f in files:
            if not f.endswith(".cs"):
                continue
            path = os.path.join(root, f)
            text = open(path, encoding="utf-8", errors="replace").read()
            rel = os.path.relpath(path, SERVER)
            for p in PATTERNS:
                for m in p.finditer(text):
                    sid = num(m.group(1))
                    if not 0 < sid < 0x10000:
                        continue
                    u = uses[sid]
                    u["count"] += 1
                    u["files"].add(rel)
                    rnd = "A" if EVERYDAY.search(rel) else "B" if MAGIC_SKILLS.search(rel) else "E"
                    u["round"] = min(u["round"], rnd)
            for m in BASE.finditer(text):
                base = num(m.group(1))
                if 0 < base < 0x10000:
                    cls = CLASS.search(text)
                    families[base].add(cls.group(1) if cls else f[:-3])
    return uses, families


def uop_names(uo):
    """{sound id: (name, seconds)} from the official soundLegacyMUL.uop (names and lengths only)."""
    path = os.path.join(uo, "soundLegacyMUL.uop")
    if not os.path.exists(path):
        return {}
    want = {uop_hash(f"build/soundlegacymul/{i:08d}.dat"): i for i in range(0x1000)}
    out = {}
    with open(path, "rb") as fh:
        head = fh.read(28)
        if head[:4] != b"MYP\0":
            return {}
        next_block = struct.unpack_from("<q", head, 12)[0]
        while next_block:
            fh.seek(next_block)
            count, next_block = struct.unpack("<iq", fh.read(12))
            entries = [struct.unpack("<qiiiQIh", fh.read(34)) for _ in range(count)]
            for offset, hlen, clen, dlen, h, _, _ in entries:
                if offset and h in want:
                    here = fh.tell()
                    fh.seek(offset + hlen)
                    name = fh.read(40).split(b"\0")[0].decode("ascii", "replace").strip()
                    fh.seek(here)
                    out[want[h]] = (name, max(0, dlen - 40) / 44100)
    return out


def uop_hash(s):
    """Jenkins lookup3 hashlittle2, as the UOP format uses for file names."""
    k = s.lower().encode("ascii")
    n = len(k)
    a = b = c = (0xDEADBEEF + n) & 0xFFFFFFFF
    M = 0xFFFFFFFF

    def rot(x, r):
        return ((x << r) | (x >> (32 - r))) & M

    i = 0
    while n - i > 12:
        a = (a + int.from_bytes(k[i:i + 4], "little")) & M
        b = (b + int.from_bytes(k[i + 4:i + 8], "little")) & M
        c = (c + int.from_bytes(k[i + 8:i + 12], "little")) & M
        a = (a - c) & M; a ^= rot(c, 4); c = (c + b) & M
        b = (b - a) & M; b ^= rot(a, 6); a = (a + c) & M
        c = (c - b) & M; c ^= rot(b, 8); b = (b + a) & M
        a = (a - c) & M; a ^= rot(c, 16); c = (c + b) & M
        b = (b - a) & M; b ^= rot(a, 19); a = (a + c) & M
        c = (c - b) & M; c ^= rot(b, 4); b = (b + a) & M
        i += 12
    rest = k[i:] + b"\0" * 12
    if n - i > 0:
        a = (a + int.from_bytes(rest[0:4], "little")) & M
        b = (b + int.from_bytes(rest[4:8], "little")) & M
        c = (c + int.from_bytes(rest[8:12], "little")) & M
        c ^= b; c = (c - rot(b, 14)) & M
        a ^= c; a = (a - rot(c, 11)) & M
        b ^= a; b = (b - rot(a, 25)) & M
        c ^= b; c = (c - rot(b, 16)) & M
        a ^= c; a = (a - rot(c, 4)) & M
        b ^= a; b = (b - rot(a, 14)) & M
        c ^= b; c = (c - rot(b, 24)) & M
    return (b << 32) | c


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--uo")
    args = ap.parse_args()
    uses, families = scan_server()
    names = uop_names(args.uo) if args.uo else {}

    rows = {}  # id -> dict
    for sid, label in CLIENT_SOUNDS.items():
        rows[sid] = {"id": sid, "round": "A", "uses": 100, "what": label}
    for sid, u in uses.items():
        r = rows.setdefault(sid, {"id": sid, "round": u["round"], "uses": 0, "what": ""})
        r["uses"] += u["count"]
        r["round"] = min(r["round"], u["round"])
        if not r["what"]:
            r["what"] = ", ".join(sorted({os.path.splitext(os.path.basename(f))[0] for f in u["files"]})[:3])
    voices = []
    for base, creatures in sorted(families.items(), key=lambda kv: -len(kv[1])):
        voices.append({"base": base, "creatures": sorted(creatures), "ids": list(range(base, base + 5))})
        for i, part in enumerate(("idle", "notice", "attack", "hurt", "death")):
            sid = base + i
            if sid not in rows or rows[sid]["round"] == "E":
                rows[sid] = {"id": sid, "round": "C", "uses": len(creatures),
                             "what": f"{part}: {', '.join(sorted(creatures)[:3])}"}
    for r in rows.values():
        if r["id"] in names:
            r["ea"], r["seconds"] = names[r["id"]][0], round(names[r["id"]][1], 2)

    json.dump({"sounds": sorted(rows.values(), key=lambda r: r["id"]), "voices": voices},
              open(os.path.join(HERE, "sound-list.json"), "w"), indent=1)

    titles = {"A": "everyday: footsteps, combat, clicks, doors, drops, potions",
              "B": "magic and skills: spells, crafting, gathering",
              "C": "creature voices (5 per family: idle, notice, attack, hurt, death)",
              "E": "everything else the code plays"}
    md = ["# Sound list", "",
          "Every sound the game plays, most heard first. Made by `soundlist.py` (run it again after big changes).",
          "Make each one as `tools/audio/sounds/0xNNNN.wav` (22,050 Hz, mono, 16-bit) or as a recipe in",
          "`tools/audio/recipes/0xNNNN.json` (see `soundforge.py`). *EA name* and *length* describe the sound being",
          "replaced, so the new one fits the same moment; nothing else of it is used.", ""]
    for rnd in "ABCE":
        list_ = sorted((r for r in rows.values() if r["round"] == rnd), key=lambda r: (-r["uses"], r["id"]))
        if not list_:
            continue
        md += [f"## Round {rnd}: {len(list_)} sounds ({titles[rnd]})", "",
               "| Sound | Uses | Where / what | EA name | Length |", "|---|---|---|---|---|"]
        for r in list_:
            md.append(f"| 0x{r['id']:04X} | {r['uses']} | {r['what']} | {r.get('ea', '')} | "
                      f"{str(r['seconds']) + ' s' if 'seconds' in r else ''} |")
        md.append("")
    open(os.path.join(HERE, "SOUND-LIST.md"), "w", encoding="utf-8").write("\n".join(md))
    counts = {k: sum(1 for r in rows.values() if r["round"] == k) for k in "ABCE"}
    print(f"SOUND-LIST.md: {len(rows)} sounds {counts}, {len(voices)} creature voice families, "
          f"{len(names)} EA names read")


if __name__ == "__main__":
    main()
