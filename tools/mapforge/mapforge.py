"""MapForge: generates custom cave dungeons into an unused void area of Felucca.

It never touches the official game files. It reads them from the UO folder, applies the
dungeons to copies, and writes the copies to the output folder:
    map0LegacyMUL.uop, staidx0.mul, statics0.mul   (load these on the server and the client)
    ShardDungeons.json                              (layout the server uses to add regions,
                                                     portals, spawners and bosses)

Usage:
    python mapforge.py --uo "C:\\Program Files (x86)\\Electronic Arts\\Ultima Online Classic"
                       --config dungeons.json --out ..\\..\\Distribution\\MapData
                       --layout ..\\..\\Distribution\\Data\\ShardDungeons.json

The same config + seed always produces the same dungeon.
"""
import argparse
import json
import os
import random
import sys

from uofiles import LandMap, Statics
import themes

VOID_LAND = {0x244, 0x1FA, 0x1FB, 0x1FC, 0x1FD, 0x1FE, 0x1FF, 0x2}
CAVE_FLOOR = list(range(0x245, 0x24A))  # land "cave" tiles that are walkable (0x24A+ are impassable wall pieces)
BRAZIER = 0x0E31                         # light source
ROCKS = [0x1363, 0x1364, 0x1365, 0x1366, 0x1368, 0x1369, 0x136B, 0x136C]
DEBRIS = [0x1771, 0x1773, 0x1774, 0x1776]  # small walkable rubble

FACET_W, FACET_H = 7168, 4096


class Room:
    def __init__(self, x, y, w, h):
        self.x, self.y, self.w, self.h = x, y, w, h

    @property
    def center(self):
        if hasattr(self, "cx"):
            return self.cx, self.cy
        return self.x + self.w // 2, self.y + self.h // 2

    def overlaps(self, other, margin):
        return not (self.x + self.w + margin <= other.x or other.x + other.w + margin <= self.x or
                    self.y + self.h + margin <= other.y or other.y + other.h + margin <= self.y)

    def to_json(self):
        cx, cy = self.center
        return {"x": self.x, "y": self.y, "w": self.w, "h": self.h, "cx": cx, "cy": cy}


def carve_blob(rng, cx, cy, size, floor):
    """Irregular cavern: a union of overlapping ellipses around (cx, cy). Returns its tiles."""
    tiles = set()
    for _ in range(rng.randint(3, 6)):
        ox = cx + rng.randint(-size // 2, size // 2)
        oy = cy + rng.randint(-size // 2, size // 2)
        rx = rng.randint(max(4, size // 3), size)
        ry = rng.randint(max(4, size // 3), size)
        for x in range(ox - rx, ox + rx + 1):
            for y in range(oy - ry, oy + ry + 1):
                if ((x - ox) / rx) ** 2 + ((y - oy) / ry) ** 2 <= 1.0:
                    tiles.add((x, y))
    floor |= tiles
    return tiles


def carve_tunnel(rng, a, b, width, floor):
    """Winding tunnel from a to b: a biased random walk with a round brush."""
    (x, y), (tx, ty) = a, b
    r = width // 2
    steps = 0
    while (abs(x - tx) > 1 or abs(y - ty) > 1) and steps < 20000:
        steps += 1
        if rng.random() < 0.6:
            if abs(tx - x) > abs(ty - y):
                x += 1 if tx > x else -1
            else:
                y += 1 if ty > y else -1
        else:
            dx, dy = rng.choice(((1, 0), (-1, 0), (0, 1), (0, -1)))
            x += dx
            y += dy
        for bx in range(x - r, x + r + 1):
            for by in range(y - r, y + r + 1):
                if (bx - x) ** 2 + (by - y) ** 2 <= r * r + 1:
                    floor.add((bx, by))


def generate_layout(rng, x0, y0, size, room_count, min_room, max_room, corridor_width):
    """Caverns (irregular blobs) connected by winding tunnels. min/max_room are cavern radii."""
    margin = max_room + 8
    centers = []
    attempts = 0
    while len(centers) < room_count and attempts < room_count * 400:
        attempts += 1
        rad = rng.randint(min_room, max_room)
        cx = rng.randint(x0 + margin, x0 + size - margin)
        cy = rng.randint(y0 + margin, y0 + size - margin)
        if all((cx - ox) ** 2 + (cy - oy) ** 2 >= (rad + orad + 4) ** 2 for ox, oy, orad in centers):
            centers.append((cx, cy, rad))

    def dist(i, j):
        return abs(centers[i][0] - centers[j][0]) + abs(centers[i][1] - centers[j][1])

    connected = {0}
    edges = []
    while len(connected) < len(centers):
        best = None
        for i in connected:
            for j in range(len(centers)):
                if j not in connected and (best is None or dist(i, j) < best[0]):
                    best = (dist(i, j), i, j)
        edges.append((best[1], best[2]))
        connected.add(best[2])
    for _ in range(max(1, len(centers) // 3)):
        i, j = rng.sample(range(len(centers)), 2)
        if (i, j) not in edges and (j, i) not in edges:
            edges.append((i, j))

    floor = set()
    rooms = []
    room_tiles = set()
    for cx, cy, rad in centers:
        tiles = carve_blob(rng, cx, cy, rad, floor)
        room_tiles |= tiles
        xs = [t[0] for t in tiles]
        ys = [t[1] for t in tiles]
        room = Room(min(xs), min(ys), max(xs) - min(xs) + 1, max(ys) - min(ys) + 1)
        room.cx, room.cy = cx, cy
        rooms.append(room)

    for i, j in edges:
        carve_tunnel(rng, centers[i][:2], centers[j][:2], corridor_width, floor)

    # Keep everything inside the dungeon's square (with a 2-tile void border).
    floor = {(x, y) for (x, y) in floor if x0 + 2 <= x < x0 + size - 2 and y0 + 2 <= y < y0 + size - 2}
    room_tiles &= floor

    entrance = 0
    boss = max(range(len(rooms)), key=lambda k: dist(entrance, k))
    return rooms, floor, room_tiles, edges, entrance, boss


def build_sanctum(s, land, statics):
    """A single hand-dressed cavern (e.g. Kaelin's sanctum). Returns its layout entry.

    Config: {"name", "cx", "cy", "radius", "seed"}. Decorations are placed at fixed offsets from the
    centre; the server places the NPCs, shrine and portals itself."""
    rng = random.Random(s.get("seed", 1))
    cx, cy, radius = s["cx"], s["cy"], s.get("radius", 10)
    x0, y0, x1, y1 = cx - radius * 2, cy - radius * 2, cx + radius * 2, cy + radius * 2

    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            if land.get(x, y)[0] not in VOID_LAND:
                sys.exit(f"{s['name']}: area at {x},{y} is not empty void; pick another location")
    for bx in range(x0 // 8, x1 // 8 + 1):
        for by in range(y0 // 8, y1 // 8 + 1):
            if statics.block_entries(bx, by):
                sys.exit(f"{s['name']}: area has existing statics near block {bx},{by}")

    # Cavern: an irregular blob around a guaranteed round chamber.
    floor = set()
    carve_blob(rng, cx, cy, radius - 2, floor)
    for x in range(cx - radius, cx + radius + 1):
        for y in range(cy - radius, cy + radius + 1):
            if (x - cx) ** 2 + (y - cy) ** 2 <= (radius - 2) ** 2:
                floor.add((x, y))
    floor = {(x, y) for (x, y) in floor if x0 < x < x1 and y0 < y < y1}

    for (x, y) in floor:
        land.set(x, y, rng.choice(themes.CAVE), 0)
    # Flagstone study floor in the middle.
    for (x, y) in floor:
        if (x - cx) ** 2 + (y - cy) ** 2 <= 16:
            land.set(x, y, rng.choice(themes.FLAGSTONE), 0)

    blocks = {}

    def add(dx, dy, tile, z=0, hue=0):
        x, y = cx + dx, cy + dy
        if (x, y) in floor:
            blocks.setdefault((x // 8, y // 8), []).append((tile, x % 8, y % 8, z, hue))

    # North wall of bookcases, with candelabras at the ends.
    for i, dx in enumerate(range(-3, 4)):
        add(dx, -6, [0xA97, 0xA98, 0xA99, 0xA9A, 0xA9B, 0xA9C][i % 6])
    add(-4, -6, 0xB1D)
    add(4, -6, 0xB1D)
    # Reading table with a globe and a crystal ball nearby.
    add(4, -2, 0xB34)
    add(4, -1, 0xB35)
    add(5, -2, 0x1047)
    add(5, 0, 0xE2D)
    # Braziers for light.
    for dx, dy in ((-6, -1), (6, 1), (-3, 5), (3, 5)):
        add(dx, dy, 0xE31)
    # Shards of Mondain's Gem growing from the cave floor.
    for dx, dy in ((-6, -5), (6, -5), (-7, 3), (7, 4)):
        add(dx, dy, 0x2FE6, 0, 0x21)
    # Glowing runes in a ring around the study.
    for dx, dy in ((0, -4), (3, -3), (4, 2), (2, 4), (-2, 4), (-4, 2), (-3, -3)):
        add(dx, dy, rng.choice(themes.GLOW_RUNE))
    # Scattered rubble and mushrooms at the cave edges.
    for (x, y) in sorted(floor):
        d2 = (x - cx) ** 2 + (y - cy) ** 2
        if d2 > (radius - 3) ** 2 and rng.random() < 0.05:
            add(x - cx, y - cy, rng.choice(themes.MUSHROOMS + themes.DEBRIS))

    for (bx, by), entries in blocks.items():
        statics.set_block(bx, by, statics.block_entries(bx, by) + entries)

    print(f"  {s['name']}: {len(floor)} floor tiles, {sum(len(v) for v in blocks.values())} decorations")
    return {
        "name": s["name"],
        "center": {"x": cx, "y": cy, "z": 0},
        "area": {"x1": x0, "y1": y0, "x2": x1, "y2": y1}
    }


def check_walkable_floor(tiledata_path):
    """Stops if any floor tile is flagged impassable in tiledata (land flags: 0x40 = Impassable)."""
    import struct
    data = open(tiledata_path, "rb").read()
    bad = []
    for tile in sorted(set(CAVE_FLOOR + themes.FLAGSTONE + themes.MARBLE + themes.SNOW + themes.DIRT)):
        group, index = divmod(tile, 32)
        offset = group * (4 + 32 * 30) + 4 + index * 30
        flags = struct.unpack_from("<Q", data, offset)[0]
        if flags & 0x40:
            bad.append(hex(tile))
    if bad:
        sys.exit(f"Floor tiles {', '.join(bad)} are impassable in tiledata; fix CAVE_FLOOR")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--uo", required=True)
    ap.add_argument("--config", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--layout", required=True)
    args = ap.parse_args()

    cfg = json.load(open(args.config, encoding="utf-8"))
    uo = args.uo

    print("Reading game files...")
    check_walkable_floor(os.path.join(uo, "tiledata.mul"))
    land = LandMap(bytearray(open(os.path.join(uo, "map0LegacyMUL.uop"), "rb").read()), "map0legacymul", FACET_W, FACET_H)
    statics = Statics(open(os.path.join(uo, "staidx0.mul"), "rb").read(),
                      open(os.path.join(uo, "statics0.mul"), "rb").read(), FACET_H)

    layout = {"generatedBy": "MapForge", "map": "Felucca", "dungeons": []}

    for d in cfg["dungeons"]:
        rng = random.Random(d.get("seed", 1))
        x0, y0, size = d["x"], d["y"], d["size"]

        # Refuse to build anywhere that isn't empty void.
        for x in range(x0, x0 + size, 2):
            for y in range(y0, y0 + size, 2):
                if land.get(x, y)[0] not in VOID_LAND:
                    sys.exit(f"{d['name']}: area at {x},{y} is not empty void; pick another location")
        for bx in range(x0 // 8, (x0 + size) // 8 + 1):
            for by in range(y0 // 8, (y0 + size) // 8 + 1):
                if statics.block_entries(bx, by):
                    sys.exit(f"{d['name']}: area has existing statics near block {bx},{by}")

        rooms, floor, room_tiles, edges, entrance, boss = generate_layout(
            rng, x0, y0, size, d.get("rooms", 10), d.get("minRoom", 9), d.get("maxRoom", 18), d.get("corridorWidth", 3)
        )

        # Statics, grouped per 8x8 block.
        blocks = {}

        def add_static(x, y, tile, z=0, hue=0):
            blocks.setdefault((x // 8, y // 8), []).append((tile, x % 8, y % 8, z, hue))

        kept = themes.decorate(rng, d.get("decor", "young"), rooms, floor, room_tiles, entrance, boss, land, add_static)
        print(f"  {d['name']}: theme {d.get('decor', 'young')}, {kept} blocking props, "
              f"{sum(len(v) for v in blocks.values())} decorations")

        for (bx, by), entries in blocks.items():
            statics.set_block(bx, by, statics.block_entries(bx, by) + entries)

        ex, ey = rooms[entrance].center
        layout["dungeons"].append({
            "name": d["name"],
            "theme": d.get("theme", ""),
            "youngOnly": d.get("youngOnly", False),
            "area": {"x1": x0, "y1": y0, "x2": x0 + size - 1, "y2": y0 + size - 1},
            "entrance": {"x": ex, "y": ey, "z": 0},
            "townPortal": d["townPortal"],
            "spawns": d["spawns"],
            "boss": d.get("boss"),
            "entranceRoom": entrance,
            "bossRoom": boss,
            "rooms": [r.to_json() for r in rooms]
        })
        print(f"  {d['name']}: {len(rooms)} rooms, {len(floor)} floor tiles, entrance {ex},{ey}")

    layout["sanctums"] = [build_sanctum(s, land, statics) for s in cfg.get("sanctums", [])]

    os.makedirs(args.out, exist_ok=True)
    open(os.path.join(args.out, "map0LegacyMUL.uop"), "wb").write(land.data)
    open(os.path.join(args.out, "staidx0.mul"), "wb").write(statics.idx)
    open(os.path.join(args.out, "statics0.mul"), "wb").write(statics.mul)
    os.makedirs(os.path.dirname(os.path.abspath(args.layout)), exist_ok=True)
    json.dump(layout, open(args.layout, "w", encoding="utf-8"), indent=2)
    print(f"Wrote map files to {args.out} and layout to {args.layout}")


if __name__ == "__main__":
    main()
