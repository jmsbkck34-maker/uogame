"""Step 4 of CARVING.md: stitch finished pieces into one region and write it into a COPY of the map.

    python tools/worldgen/stitch.py recipes/region-1.json <source MapData folder> [--no-write]

The region recipe lists pieces side by side (west to east, equal heights, offsets in tiles from "origin").
Per seam: heights ease over "blend" tiles, ground tiles dither towards the other side, and a few water
tiles at the seam turn into beach. Then roads are joined: the cheapest walkable path between the anchors
(existing roads are cheap, water and buildings are blocked), laid 2 tiles wide.
The source folder is only read. Writes out/MapData/{map0LegacyMUL.uop,staidx0.mul,statics0.mul} (git-ignored),
pieces/<name>/final/ for render.py, and out/region/<name>.png (top-down picture with our art colours).
"""
import heapq
import json
import math
import os
import random
import sys

import reshape
from uofiles import LandMap, Statics  # noqa: F401 (overview puts mapforge on sys.path)

HERE = os.path.dirname(os.path.abspath(__file__))
FACET_W, FACET_H = 7168, 4096
SIDE_TURN = {"west": "north", "north": "east", "east": "south", "south": "west"}
SCATTER_IDS = {t for group in reshape.SCATTER.values() for tiles in group for t in tiles}
POOLS = reshape.load_pools(os.path.join(HERE, "remaps", "ground.json"))
WATER = set(POOLS["water"])
ROAD = set(POOLS["dirt"]) | set(POOLS["floor"]) | {k["floor"] for k in reshape.KITS}
GROUND_COST = {**{t: 1.0 for t in POOLS["grass"]}, **{t: 1.5 for t in POOLS["forest"]},
               **{t: 1.2 for t in POOLS["sand"]}, **{t: 4.0 for t in POOLS["rock"]}}


def load_piece(name, turns):
    final = os.path.join(HERE, "pieces", name, "final")
    land = json.load(open(os.path.join(final, "land.json")))
    statics = json.load(open(os.path.join(final, "statics.json")))
    markers = json.load(open(os.path.join(final, "markers.json")))
    for _ in range(turns % 4):  # clockwise quarter turn; only for pieces without oriented walls or fences
        h, w = len(land), len(land[0])
        land = [[land[h - 1 - nx][ny] for nx in range(h)] for ny in range(w)]
        statics = [[t, h - 1 - y, x, z, hue] for t, x, y, z, hue in statics]
        for key, value in list(markers.items()):
            if key in ("dock", "center") and len(value) >= 2:
                x, y = value[:2]
                markers[key] = [h - 1 - y, x] + ([SIDE_TURN[value[2]]] if len(value) > 2 else [])
            elif key in ("green", "buildings"):
                del markers[key]
    return land, statics, markers


def value_noise(seed, cell):
    """Smooth 0..1 noise, so blended ground forms soft patches instead of per-tile confetti."""
    rng, lattice = random.Random(seed), {}

    def corner(i, j):
        if (i, j) not in lattice:
            lattice[(i, j)] = rng.random()
        return lattice[(i, j)]

    def sample(x, y):
        i, j, fx, fy = int(x // cell), int(y // cell), (x % cell) / cell, (y % cell) / cell
        fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
        top = corner(i, j) * (1 - fx) + corner(i + 1, j) * fx
        bottom = corner(i, j + 1) * (1 - fx) + corner(i + 1, j + 1) * fx
        return top * (1 - fy) + bottom * fy
    return sample


class Region:
    def __init__(self, recipe):
        self.name = recipe["name"]
        self.ox, self.oy = recipe["origin"]
        self.blend = recipe.get("blend", 12)
        self.rng = random.Random(self.name)
        self.parts = []
        for part in recipe["pieces"]:
            land, statics, markers = load_piece(part["piece"], part.get("rotate", 0) // 90)
            self.parts.append({"name": part["piece"], "x": part["at"][0], "y": part["at"][1],
                               "w": len(land[0]), "h": len(land), "markers": markers})
            self.parts[-1]["land"], self.parts[-1]["statics"] = land, statics
        self.w = max(p["x"] + p["w"] for p in self.parts)
        self.h = max(p["y"] + p["h"] for p in self.parts)
        self.tile = [[None] * self.w for _ in range(self.h)]
        self.z = [[0] * self.w for _ in range(self.h)]
        self.statics = {}
        for part in self.parts:
            for y, row in enumerate(part["land"]):
                for x, (tile, z) in enumerate(row):
                    self.tile[part["y"] + y][part["x"] + x], self.z[part["y"] + y][part["x"] + x] = tile, z
            for tile, x, y, z, hue in part["statics"]:
                self.statics.setdefault((part["x"] + x, part["y"] + y), []).append([tile, z, hue])
        if any(t is None for row in self.tile for t in row):
            raise SystemExit("pieces leave gaps; place them edge to edge")

    def world(self, part, marker):
        x, y = part["markers"][marker][:2]
        return part["x"] + x, part["y"] + y

    def seam(self, left, right):
        s, band = right["x"], self.blend
        if left["x"] + left["w"] != s or left["y"] != right["y"] or left["h"] != right["h"]:
            raise SystemExit(f"{left['name']} and {right['name']} must touch along a full edge")
        y0, y1 = left["y"], left["y"] + left["h"]

        def edge(x_range, y):
            zs = [self.z[y][x] for x in x_range if self.tile[y][x] not in WATER]
            return sum(zs) / len(zs) if zs else None

        mid = []
        for y in range(y0, y1):
            a, b = edge(range(s - 4, s), y), edge(range(s, s + 4), y)
            mid.append((a + b) / 2 if a is not None and b is not None else None)
        known = [m for m in mid if m is not None]
        fill = known[0] if known else 0
        for i, m in enumerate(mid):
            fill = m if m is not None else fill
            mid[i] = fill
        smooth = [sum(mid[max(0, i - 6):i + 7]) / len(mid[max(0, i - 6):i + 7]) for i in range(len(mid))]

        noise = value_noise(f"{self.name}-{s}", 7)
        changes = []
        for y in range(y0, y1):
            for d in range(band):
                weight = 1 - d / band
                a, b = (s - 1 - d, y), (s + d, y)
                for here, there in ((a, b), (b, a)):
                    tile, other = self.tile[here[1]][here[0]], self.tile[there[1]][there[0]]
                    z = self.z[here[1]][here[0]]
                    new_tile = tile
                    if tile in WATER and other not in WATER:
                        new_tile = self.rng.choice(POOLS["sand"])
                    elif tile not in WATER and other not in WATER and noise(here[0], here[1]) < 0.5 * weight:
                        new_tile = other
                    new_z = z if tile in WATER and new_tile in WATER else round(z + (smooth[y - y0] - z) * weight)
                    changes.append((here, new_tile, new_z))
        for (x, y), tile, z in changes:
            dz = z - self.z[y][x]
            swapped = tile != self.tile[y][x]
            kept = []
            for item in self.statics.get((x, y), []):
                if swapped and item[0] in SCATTER_IDS:
                    continue
                item[1] += dz
                kept.append(item)
            if kept:
                self.statics[(x, y)] = kept
            else:
                self.statics.pop((x, y), None)
            self.tile[y][x], self.z[y][x] = tile, z

    def blocked(self, x, y):
        return any(item[0] not in SCATTER_IDS for item in self.statics.get((x, y), []))

    def nearest_free(self, x, y):
        for radius in range(0, 40):
            for dy in range(-radius, radius + 1):
                for dx in range(-radius, radius + 1):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < self.w and 0 <= ny < self.h and self.tile[ny][nx] not in WATER and not self.blocked(nx, ny):
                        return nx, ny
        raise SystemExit(f"no walkable tile near {x},{y}")

    def road_path(self, start, goal):
        def cost(x, y):
            tile = self.tile[y][x]
            if tile in WATER or ((x, y) not in (start, goal) and self.blocked(x, y)):
                return None
            return 0.3 if tile in ROAD else GROUND_COST.get(tile, 2.0)

        best, parent, heap = {start: 0.0}, {}, [(0.0, start)]
        while heap:
            spent, here = heapq.heappop(heap)
            if here == goal:
                break
            if spent > best[here]:
                continue
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    nx, ny = here[0] + dx, here[1] + dy
                    if (dx or dy) and 0 <= nx < self.w and 0 <= ny < self.h:
                        step = cost(nx, ny)
                        if step is None:
                            continue
                        total = spent + step * math.hypot(dx, dy) + 3 * abs(self.z[ny][nx] - self.z[here[1]][here[0]])
                        if total < best.get((nx, ny), 1e18):
                            best[(nx, ny)], parent[(nx, ny)] = total, here
                            heapq.heappush(heap, (total, (nx, ny)))
        if goal not in parent and start != goal:
            raise SystemExit(f"no road possible from {start} to {goal}")
        path, here = [goal], goal
        while here != start:
            here = parent[here]
            path.append(here)
        return path[::-1]

    def lay_road(self, path):
        laid = 0
        for px, py in path:
            for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)):
                x, y = px + dx, py + dy
                if not (0 <= x < self.w and 0 <= y < self.h) or self.tile[y][x] in WATER or self.blocked(x, y):
                    continue
                if self.tile[y][x] not in ROAD:
                    self.tile[y][x] = self.rng.choice(POOLS["dirt"])
                    laid += 1
                kept = [item for item in self.statics.get((x, y), []) if item[0] not in SCATTER_IDS]
                if kept:
                    self.statics[(x, y)] = kept
                else:
                    self.statics.pop((x, y), None)
        return laid

    def anchors(self):
        town, forest, coast = self.parts
        found = [self.world(town, "center")]
        road = [(town_x, town_y) for town_y in range(forest["y"], forest["y"] + forest["h"])
                for town_x in range(forest["x"], forest["x"] + forest["w"]) if self.tile[town_y][town_x] in POOLS["dirt"]]
        cx, cy = forest["x"] + forest["w"] // 2, forest["y"] + forest["h"] // 2
        found.append(min(road, key=lambda t: math.hypot(t[0] - cx, t[1] - cy)) if road else (cx, cy))
        found.append(self.nearest_free(*self.world(coast, "dock")))
        return found

    def preview_markers(self):
        town = self.parts[0]
        return {"center": list(self.world(town, "center"))}


def average_colours():
    from PIL import Image
    cache = {}

    def colour(kind, tile):
        key = (kind, tile)
        if key not in cache:
            path = os.path.join(reshape.ART, kind, "0x%04X.png" % tile)
            pixels = [p for p in Image.open(path).convert("RGBA").getdata() if p[3] > 40]
            cache[key] = tuple(sum(p[i] for p in pixels) // len(pixels) for i in range(3)) if pixels else (255, 0, 255)
        return cache[key]
    return colour


def top_down(region, path, scale=3, roads=()):
    from PIL import Image
    colour = average_colours()
    image = Image.new("RGB", (region.w * scale, region.h * scale))
    px = image.load()
    for y in range(region.h):
        for x in range(region.w):
            c = colour("land", region.tile[y][x])
            slope = region.z[y][x] - region.z[min(y + 1, region.h - 1)][min(x + 1, region.w - 1)]
            shade = max(0.6, min(1.5, 1 + 0.07 * slope)) if region.tile[y][x] not in WATER else 1
            items = sorted(region.statics.get((x, y), []), key=lambda item: item[1])
            if items:
                c = colour("static", items[-1][0])
            c = tuple(min(255, int(v * shade)) for v in c)
            for dy in range(scale):
                for dx in range(scale):
                    px[x * scale + dx, y * scale + dy] = c
    from PIL import ImageDraw
    draw = ImageDraw.Draw(image)
    for part in region.parts:
        draw.rectangle((part["x"] * scale, part["y"] * scale, (part["x"] + part["w"]) * scale - 1,
                        (part["y"] + part["h"]) * scale - 1), outline=(255, 255, 255))
        draw.text((part["x"] * scale + 6, part["y"] * scale + 4), part["name"], fill=(255, 255, 255))
    for x, y in roads:
        draw.ellipse((x * scale - 5, y * scale - 5, x * scale + 5, y * scale + 5), outline=(255, 60, 60), width=2)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    image.save(path)


def write_piece(region, name):
    out = os.path.join(HERE, "pieces", name, "final")
    os.makedirs(out, exist_ok=True)
    json.dump([[[region.tile[y][x], region.z[y][x]] for x in range(region.w)] for y in range(region.h)],
              open(os.path.join(out, "land.json"), "w"))
    json.dump([[t, x, y, z, hue] for (x, y), items in region.statics.items() for t, z, hue in items],
              open(os.path.join(out, "statics.json"), "w"))
    json.dump(region.preview_markers(), open(os.path.join(out, "markers.json"), "w"))


def write_map(region, source, out):
    for name in ("map0LegacyMUL.uop", "staidx0.mul", "statics0.mul"):
        if not os.path.exists(os.path.join(source, name)):
            raise SystemExit(f"{name} not found in {source}")
    land = LandMap(bytearray(open(os.path.join(source, "map0LegacyMUL.uop"), "rb").read()), "map0legacymul", FACET_W, FACET_H)
    statics = Statics(open(os.path.join(source, "staidx0.mul"), "rb").read(),
                      open(os.path.join(source, "statics0.mul"), "rb").read(), FACET_H)
    if region.ox % 8 or region.oy % 8 or any(p["x"] % 8 or p["y"] % 8 for p in region.parts):
        raise SystemExit("origin and piece offsets must be multiples of 8")
    if region.ox + region.w > FACET_W or region.oy + region.h > FACET_H:
        raise SystemExit("region does not fit in the facet")
    # The east strip holds only filler land (mostly 0x244 void with a few cave edge ids); statics must be empty.
    blocks = {}
    for (x, y), items in region.statics.items():
        for tile, z, hue in items:
            gx, gy = region.ox + x, region.oy + y
            blocks.setdefault((gx // 8, gy // 8), []).append((tile, gx % 8, gy % 8, z, hue))
    for bx in range(region.ox // 8, (region.ox + region.w) // 8):
        for by in range(region.oy // 8, (region.oy + region.h) // 8):
            if statics.block_entries(bx, by):
                raise SystemExit(f"statics already exist in block {bx},{by}")
    for y in range(region.h):
        for x in range(region.w):
            land.set(region.ox + x, region.oy + y, region.tile[y][x], max(-128, min(127, region.z[y][x])))
    for (bx, by), entries in blocks.items():
        statics.set_block(bx, by, entries)
    os.makedirs(out, exist_ok=True)
    open(os.path.join(out, "map0LegacyMUL.uop"), "wb").write(land.data)
    open(os.path.join(out, "staidx0.mul"), "wb").write(statics.idx)
    open(os.path.join(out, "statics0.mul"), "wb").write(statics.mul)


def main():
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    recipe = json.load(open(sys.argv[1], encoding="utf-8"))
    region = Region(recipe)
    reshape.plain_ground(region.tile, POOLS, region.rng)  # edge tiles are recomputed after blending
    for left, right in zip(region.parts, region.parts[1:]):
        region.seam(left, right)
    points = region.anchors()
    laid = 0
    for a, b in zip(points, points[1:]):
        laid += region.lay_road(region.road_path(a, b))
    reshape.autotile(region.tile, POOLS, region.rng)
    problems = reshape.validate(type("R", (), {"statics": [(t, 0, 0, 0, 0, "x") for items in region.statics.values()
                                                           for t, _z, _h in items], "tiles": region.tile})())
    if problems:
        raise SystemExit("; ".join(problems))
    world = [(region.ox + x, region.oy + y) for x, y in points]
    top_down(region, os.path.join(HERE, "out", "region", region.name + ".png"), roads=points)
    write_piece(region, region.name)
    summary = {"origin": [region.ox, region.oy], "size": [region.w, region.h], "town_center": world[0],
               "forest_road": world[1], "dock": world[2], "new_road_tiles": laid}
    os.makedirs(os.path.join(HERE, "out", "region"), exist_ok=True)
    json.dump(summary, open(os.path.join(HERE, "out", "region", region.name + ".json"), "w"), indent=2)
    if "--no-write" not in sys.argv:
        write_map(region, sys.argv[2], os.path.join(HERE, "out", "MapData"))
    print(json.dumps(summary))


if __name__ == "__main__":
    main()
