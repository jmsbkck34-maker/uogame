"""Step 1 of CARVING.md: an overview of the whole facet, 1 pixel per 8 x 8 tiles, coloured by ground kind.

    python tools/worldgen/overview.py <UO client folder or map copy> [out folder]

Writes overview.png and grid.json (class index per block) into tools/worldgen/out/ (git-ignored).
Reads only; never writes to the map. Pure Python, no third-party packages.
"""
import json
import os
import struct
import sys
import zlib
from collections import Counter

sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "mapforge"))
from uofiles import LandMap, Statics  # noqa: E402

WIDTH, HEIGHT = 7168, 4096
DUNGEON_AREA = (6160, 3032, 7167, 4039)  # the five event dungeons written by mapforge

WET, WALL, ROOF, DOOR = 0x80, 0x10, 0x10000000, 0x20000000
LAND_GROUP, STATIC_GROUP = 4 + 32 * 30, 4 + 32 * 41
STATIC_BASE = 512 * LAND_GROUP

KINDS = ["unknown", "water", "grass", "forest", "sand", "snow", "rock", "dirt", "lava", "floor", "dungeon", "town"]
COLORS = {
    "unknown": (0, 0, 0), "water": (40, 90, 170), "grass": (120, 190, 90), "forest": (30, 110, 50),
    "sand": (230, 210, 140), "snow": (240, 245, 250), "rock": (130, 130, 130), "dirt": (150, 110, 70),
    "lava": (230, 90, 20), "floor": (190, 170, 150), "dungeon": (150, 60, 170), "town": (150, 20, 30),
}
NAME_KINDS = [
    ("grass", "grass"), ("forest", "forest"), ("jungle", "forest"), ("leaves", "forest"), ("tree", "forest"),
    ("sand", "sand"), ("snow", "snow"), ("rock", "rock"), ("obsidian", "rock"), ("embank", "rock"),
    ("dirt", "dirt"), ("furrows", "dirt"), ("lava", "lava"), ("acid", "lava"), ("cave", "floor"),
    ("stone", "floor"), ("brick", "floor"), ("cobble", "floor"), ("flagstone", "floor"), ("marble", "floor"),
    ("planks", "floor"), ("wooden", "floor"), ("tile", "floor"), ("paver", "floor"), ("crystal", "floor"),
]


def land_kinds(tiledata):
    """Ground kind index for each of the 16384 land tile ids, from tiledata names and the Wet flag."""
    kinds = []
    for tile in range(512 * 32):
        offset = (tile // 32) * LAND_GROUP + 4 + (tile % 32) * 30
        flags = struct.unpack_from("<Q", tiledata, offset)[0]
        name = tiledata[offset + 10:offset + 30].split(b"\0")[0].decode("latin1").lower()
        name = name.replace("decimated_", "")
        kind = "unknown"
        if flags & WET:
            kind = "water"
        else:
            for key, value in NAME_KINDS:
                if key in name:
                    kind = value
                    break
        kinds.append(KINDS.index(kind))
    return kinds


def building_flag_ids(tiledata):
    ids = set()
    for item in range((len(tiledata) - STATIC_BASE) // STATIC_GROUP * 32):
        offset = STATIC_BASE + (item // 32) * STATIC_GROUP + 4 + (item % 32) * 41
        if struct.unpack_from("<Q", tiledata, offset)[0] & (WALL | ROOF | DOOR):
            ids.add(item)
    return ids


def write_png(path, width, height, rows):
    raw = b"".join(b"\x00" + bytes(row) for row in rows)

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

    with open(path, "wb") as handle:
        handle.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0))
                     + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def build_grid(source):
    tiledata = open(os.path.join(source, "tiledata.mul"), "rb").read()
    kinds, buildings = land_kinds(tiledata), building_flag_ids(tiledata)
    land = LandMap(bytearray(open(os.path.join(source, "map0LegacyMUL.uop"), "rb").read()), "map0legacymul", WIDTH, HEIGHT)
    statics = Statics(open(os.path.join(source, "staidx0.mul"), "rb").read(),
                      open(os.path.join(source, "statics0.mul"), "rb").read(), HEIGHT)
    dungeon, town = KINDS.index("dungeon"), KINDS.index("town")
    grid = []
    for by in range(HEIGHT // 8):
        row = []
        for bx in range(WIDTH // 8):
            x, y = bx * 8, by * 8
            if DUNGEON_AREA[0] <= x <= DUNGEON_AREA[2] and DUNGEON_AREA[1] <= y <= DUNGEON_AREA[3]:
                row.append(dungeon)
                continue
            if sum(1 for entry in statics.block_entries(bx, by) if entry[0] in buildings) >= 3:
                row.append(town)
                continue
            votes = Counter(kinds[land.get(x + dx, y + dy)[0]] for dx, dy in ((2, 2), (6, 2), (2, 6), (6, 6)))
            row.append(votes.most_common(1)[0][0])
        grid.append(row)
    return grid


def main():
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(__file__), "out")
    os.makedirs(out, exist_ok=True)
    grid = build_grid(sys.argv[1])
    palette = [COLORS[kind] for kind in KINDS]
    write_png(os.path.join(out, "overview.png"), len(grid[0]), len(grid),
              [[channel for kind in row for channel in palette[kind]] for row in grid])
    with open(os.path.join(out, "grid.json"), "w") as handle:
        json.dump({"kinds": KINDS, "blockSize": 8, "rows": grid}, handle)
    print("wrote", os.path.join(out, "overview.png"))


if __name__ == "__main__":
    main()
