"""World art (terrain and nature reskin) checker.

Checks the PNGs in tools/worldart/land and tools/worldart/static against WORLD-ART-LIST.md and shows
progress per round. Run it before pushing:

    python worldart.py check
    python worldart.py check --uo "C:\\Program Files (x86)\\Electronic Arts\\Ultima Online Classic"

With --uo it also compares each object's size with the original piece in your own UO files (nothing is
copied or exported).

Rules checked:
  land/0xNNNN.png    64x64, fully solid (no transparency), ID is a ground piece on the list
  static/0xNNNN.png  ID is an object piece on the list, hard alpha (each pixel fully clear or fully solid),
                     not empty; with --uo, same width and height as the original
  ../shardpack/gumps/0xNNNN.png  interface pieces (GAME-ART-LIST.md): not empty; with --uo, same size as the
                     original. Soft edges are fine here. Interface files not on a list (portraits, earlier
                     interface work) are left alone.
"""
import argparse
import os
import re
import struct
import sys
import zlib

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
LIST = os.path.join(HERE, "WORLD-ART-LIST.md")
# Every art list: the world (rounds 1-4), buildings and furniture (5-9), then game art (10-15: spell effects,
# interface, gear and items).
LISTS = [LIST, os.path.join(HERE, "BUILDINGS-LIST.md"), os.path.join(HERE, "GAME-ART-LIST.md")]
GUMPS = os.path.join(HERE, "..", "shardpack", "gumps")
KINDS = {"ground": "land", "object": "static", "interface": "gump"}
NAME = re.compile(r"^0x([0-9A-Fa-f]{4})\.png$")


def load_list():
    """{(kind, id): (round, group)} from every art list."""
    wanted = {}
    for path in LISTS:
        if not os.path.exists(path):
            continue
        rnd = 0
        for line in open(path, encoding="utf-8"):
            m = re.match(r"## Round (\d+)", line)
            if m:
                rnd = int(m.group(1))
                continue
            if line.startswith("## "):
                rnd = 0  # fix lists and notes are not rounds
                continue
            cells = [c.strip() for c in line.strip().strip("|").split("|")]
            if rnd and len(cells) == 5 and cells[1] in KINDS:
                kind = KINDS[cells[1]]
                for part in cells[4].split(","):
                    a, _, b = part.strip().partition("-")
                    for i in range(int(a, 16), int(b or a, 16) + 1):
                        wanted.setdefault((kind, i), (rnd, cells[0]))
    return wanted


def original_sizes(uo):
    """Static art sizes from the player's own artLegacyMUL.uop (width, height per static ID)."""
    path = os.path.join(uo, "artLegacyMUL.uop")
    data = open(path, "rb").read()
    sizes = {}
    nxt = struct.unpack_from("<q", data, 12)[0]
    hashes = {}
    while nxt:
        count, nxt2 = struct.unpack_from("<iq", data, nxt)
        p = nxt + 12
        for _ in range(count):
            off, hl, cl, dl, h = struct.unpack_from("<qiiiQ", data, p)
            p += 34
            if off:
                hashes[h] = off + hl
        nxt = nxt2
    for sid in range(0x10000):
        off = hashes.get(uop_hash(f"build/artlegacymul/{sid + 0x4000:08d}.tga"))
        if off is not None:
            w, h = struct.unpack_from("<HH", data, off + 4)
            sizes[sid] = (w, h)
    return sizes


def bwt_gump_header(payload):
    """Read the eight-byte dimension prefix of a zlib+BWT gump."""
    symbols = list(range(256))
    decoded = bytearray()
    for index in payload[4:-1]:
        value = symbols.pop(index)
        symbols.insert(0, value)
        decoded.append(value)

    counts = struct.unpack_from("<256I", decoded)
    if not 8 <= sum(counts) <= len(decoded) - 1024:
        raise ValueError("Invalid BWT gump length")
    order = sorted((i for i, count in enumerate(counts) if count), key=lambda i: -counts[i])
    active = [0] * len(order)
    cursors = {}
    offset = 1024
    for value in order:
        active[decoded[offset]] = value
        cursors[value] = [offset + 1, offset + counts[value]]
        offset += counts[value]

    prefix = bytearray()
    while len(prefix) < 8:
        value = active[0]
        prefix.append(value)
        cursor, end = cursors[value]
        if cursor == end:
            active.pop(0)
        else:
            index = decoded[cursor]
            active.insert(index, active.pop(0))
            cursors[value][0] += 1
    return prefix


def original_gump_sizes(uo, ids):
    """Interface sprite sizes from the player's own gumpartLegacyMUL.uop."""
    data = open(os.path.join(uo, "gumpartLegacyMUL.uop"), "rb").read()
    wanted = {uop_hash(f"build/gumpartlegacymul/{i:08d}.tga"): i for i in ids}
    sizes = {}
    nxt = struct.unpack_from("<q", data, 12)[0]
    while nxt:
        count, nxt2 = struct.unpack_from("<iq", data, nxt)
        p = nxt + 12
        for _ in range(count):
            off, hl, cl, _, key, _, compression = struct.unpack_from("<qiiiQIH", data, p)
            p += 34
            if not off or key not in wanted:
                continue
            payload = off + hl
            if compression == 3:
                header = bwt_gump_header(zlib.decompress(data[payload:payload + cl]))
                size = struct.unpack("<ii", header)
            else:
                size = struct.unpack_from("<ii", data, payload)
            sizes[wanted[key]] = size
        nxt = nxt2
    return sizes


def uop_hash(s):
    # Bob Jenkins' lookup3 hashlittle2, as used by UOP files.
    s = s.encode("ascii")
    length = len(s)
    a = b = c = (0xDEADBEEF + length) & 0xFFFFFFFF
    i = 0
    M = 0xFFFFFFFF

    def rot(x, k):
        return ((x << k) | (x >> (32 - k))) & M

    while length - i > 12:
        a = (a + struct.unpack_from("<I", s, i)[0]) & M
        b = (b + struct.unpack_from("<I", s, i + 4)[0]) & M
        c = (c + struct.unpack_from("<I", s, i + 8)[0]) & M
        a = (a - c) & M; a ^= rot(c, 4); c = (c + b) & M
        b = (b - a) & M; b ^= rot(a, 6); a = (a + c) & M
        c = (c - b) & M; c ^= rot(b, 8); b = (b + a) & M
        a = (a - c) & M; a ^= rot(c, 16); c = (c + b) & M
        b = (b - a) & M; b ^= rot(a, 19); a = (a + c) & M
        c = (c - b) & M; c ^= rot(b, 4); b = (b + a) & M
        i += 12
    rest = s[i:] + b"\0" * 12
    n = length - i
    if n == 0:
        return (b << 32) | c
    a = (a + struct.unpack_from("<I", rest, 0)[0]) & M
    if n > 4:
        b = (b + struct.unpack_from("<I", rest, 4)[0]) & M
    if n > 8:
        c = (c + struct.unpack_from("<I", rest, 8)[0]) & M
    c ^= b; c = (c - rot(b, 14)) & M
    a ^= c; a = (a - rot(c, 11)) & M
    b ^= a; b = (b - rot(a, 25)) & M
    c ^= b; c = (c - rot(b, 16)) & M
    a ^= c; a = (a - rot(c, 4)) & M
    b ^= a; b = (b - rot(a, 14)) & M
    c ^= b; c = (c - rot(b, 24)) & M
    return (b << 32) | c


def check(uo=None):
    wanted = load_list()
    sizes = original_sizes(uo) if uo else {}
    problems, done = [], set()
    for kind in ("land", "static"):
        folder = os.path.join(HERE, kind)
        if not os.path.isdir(folder):
            continue
        for f in sorted(os.listdir(folder)):
            m = NAME.match(f)
            where = f"{kind}/{f}"
            if not m:
                problems.append(f"{where}: name must be 0xNNNN.png (4 hex digits)")
                continue
            art_id = int(m.group(1), 16)
            if (kind, art_id) not in wanted:
                other = "static" if kind == "land" else "land"
                hint = f" (it's on the list as {'an object' if other == 'static' else 'ground'}: move it to {other}/)" \
                    if (other, art_id) in wanted else " (not on the list)"
                problems.append(f"{where}: ID 0x{art_id:04X} isn't a {kind} piece{hint}")
                continue
            img = Image.open(os.path.join(folder, f)).convert("RGBA")
            alpha = img.split()[3]
            lo, hi = alpha.getextrema()
            if kind == "land":
                if img.size != (64, 64):
                    problems.append(f"{where}: must be 64x64, is {img.size[0]}x{img.size[1]}")
                if lo < 255:
                    problems.append(f"{where}: ground must be fully solid (has transparent pixels)")
            else:
                if hi == 0:
                    problems.append(f"{where}: image is empty")
                if sum(alpha.histogram()[1:255]):
                    problems.append(f"{where}: soft edges; each pixel must be fully clear or fully solid")
                if sizes and art_id in sizes and img.size != sizes[art_id]:
                    w, h = sizes[art_id]
                    problems.append(f"{where}: original is {w}x{h}, this is {img.size[0]}x{img.size[1]}")
            done.add((kind, art_id))

    # Interface pieces (only the ones on a list are checked).
    listed = {i for (k, i) in wanted if k == "gump"}
    gsizes = original_gump_sizes(uo, listed) if uo and listed else {}
    if os.path.isdir(GUMPS):
        for f in sorted(os.listdir(GUMPS)):
            m = NAME.match(f)
            if not m or int(m.group(1), 16) not in listed:
                continue
            gid = int(m.group(1), 16)
            where = f"shardpack/gumps/{f}"
            img = Image.open(os.path.join(GUMPS, f)).convert("RGBA")
            if img.split()[3].getextrema()[1] == 0:
                problems.append(f"{where}: image is empty")
            if gid in gsizes and img.size != gsizes[gid]:
                w, h = gsizes[gid]
                problems.append(f"{where}: original is {w}x{h}, this is {img.size[0]}x{img.size[1]}")
            done.add(("gump", gid))

    for r in sorted({v[0] for v in wanted.values()}):
        total = [k for k, v in wanted.items() if v[0] == r]
        have = [k for k in total if k in done]
        print(f"Round {r}: {len(have)} of {len(total)} pieces")
    if problems:
        print(f"\n{len(problems)} problem(s):")
        for p in problems:
            print("  " + p)
        return 1
    print("\nAll pieces OK." if done else "\nNo pieces yet.")
    return 0


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    sub = ap.add_subparsers(dest="cmd", required=True)
    c = sub.add_parser("check")
    c.add_argument("--uo", help="your UO install folder, to compare object sizes with the originals")
    args = ap.parse_args()
    sys.exit(check(args.uo))
