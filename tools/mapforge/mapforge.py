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

VOID_LAND = {0x244, 0x1FA, 0x1FB, 0x1FC, 0x1FD, 0x1FE, 0x1FF, 0x2}
CAVE_FLOOR = list(range(0x245, 0x251))   # land "cave"
BRAZIER = 0x0E31                         # light source
ROCKS = [0x1363, 0x1364, 0x1365, 0x1366, 0x1368, 0x1369, 0x136B, 0x136C]
DEBRIS = [0x1771, 0x1773, 0x1774, 0x1776]  # small walkable rubble

FACET_W, FACET_H = 7168, 4096


class Room:
    def __init__(self, x, y, w, h):
        self.x, self.y, self.w, self.h = x, y, w, h

    @property
    def center(self):
        return self.x + self.w // 2, self.y + self.h // 2

    def overlaps(self, other, margin):
        return not (self.x + self.w + margin <= other.x or other.x + other.w + margin <= self.x or
                    self.y + self.h + margin <= other.y or other.y + other.h + margin <= self.y)

    def to_json(self):
        cx, cy = self.center
        return {"x": self.x, "y": self.y, "w": self.w, "h": self.h, "cx": cx, "cy": cy}


def generate_layout(rng, x0, y0, size, room_count, min_room, max_room, corridor_width):
    rooms = []
    attempts = 0
    while len(rooms) < room_count and attempts < room_count * 200:
        attempts += 1
        w = rng.randint(min_room, max_room)
        h = rng.randint(min_room, max_room)
        x = rng.randint(x0 + 4, x0 + size - w - 4)
        y = rng.randint(y0 + 4, y0 + size - h - 4)
        room = Room(x, y, w, h)
        if all(not room.overlaps(r, 4) for r in rooms):
            rooms.append(room)

    # Minimum spanning tree over room centers, plus a few loops so it isn't a pure tree.
    def dist(a, b):
        (ax, ay), (bx, by) = a.center, b.center
        return abs(ax - bx) + abs(ay - by)

    connected = {0}
    edges = []
    while len(connected) < len(rooms):
        best = None
        for i in connected:
            for j in range(len(rooms)):
                if j not in connected:
                    d = dist(rooms[i], rooms[j])
                    if best is None or d < best[0]:
                        best = (d, i, j)
        _, i, j = best
        edges.append((i, j))
        connected.add(j)

    for _ in range(max(1, len(rooms) // 4)):
        i, j = rng.sample(range(len(rooms)), 2)
        if (i, j) not in edges and (j, i) not in edges:
            edges.append((i, j))

    floor = set()
    room_tiles = set()
    for r in rooms:
        for x in range(r.x, r.x + r.w):
            for y in range(r.y, r.y + r.h):
                floor.add((x, y))
                room_tiles.add((x, y))

    half = corridor_width // 2
    for i, j in edges:
        (ax, ay), (bx, by) = rooms[i].center, rooms[j].center
        if rng.random() < 0.5:
            corners = [(ax, ay), (bx, ay), (bx, by)]
        else:
            corners = [(ax, ay), (ax, by), (bx, by)]
        for (sx, sy), (ex, ey) in zip(corners, corners[1:]):
            for x in range(min(sx, ex) - half, max(sx, ex) + half + 1):
                for y in range(min(sy, ey) - half, max(sy, ey) + half + 1):
                    floor.add((x, y))

    # Boss room: the room farthest (by straight distance) from the entrance room.
    entrance = 0
    boss = max(range(len(rooms)), key=lambda k: dist(rooms[entrance], rooms[k]))
    return rooms, floor, room_tiles, edges, entrance, boss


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

        for (x, y) in floor:
            land.set(x, y, rng.choice(CAVE_FLOOR), 0)

        # Statics, grouped per 8x8 block.
        blocks = {}

        def add_static(x, y, tile, z=0, hue=0):
            blocks.setdefault((x // 8, y // 8), []).append((tile, x % 8, y % 8, z, hue))

        def is_edge(x, y):
            return any((x + dx, y + dy) not in floor for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))

        for r in rooms:
            # Braziers inset in the four corners light each room.
            for (bx, by) in ((r.x + 1, r.y + 1), (r.x + r.w - 2, r.y + 1), (r.x + 1, r.y + r.h - 2), (r.x + r.w - 2, r.y + r.h - 2)):
                add_static(bx, by, BRAZIER)

        corridor = floor - room_tiles
        for (x, y) in room_tiles:
            if is_edge(x, y) and rng.random() < 0.35:
                add_static(x, y, rng.choice(ROCKS))
            elif not is_edge(x, y) and rng.random() < 0.01:
                add_static(x, y, rng.choice(DEBRIS))
        for (x, y) in corridor:
            if rng.random() < 0.01:
                add_static(x, y, rng.choice(DEBRIS))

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

    os.makedirs(args.out, exist_ok=True)
    open(os.path.join(args.out, "map0LegacyMUL.uop"), "wb").write(land.data)
    open(os.path.join(args.out, "staidx0.mul"), "wb").write(statics.idx)
    open(os.path.join(args.out, "statics0.mul"), "wb").write(statics.mul)
    os.makedirs(os.path.dirname(os.path.abspath(args.layout)), exist_ok=True)
    json.dump(layout, open(args.layout, "w", encoding="utf-8"), indent=2)
    print(f"Wrote map files to {args.out} and layout to {args.layout}")


if __name__ == "__main__":
    main()
