"""Step 3 of CARVING.md: turn a carved piece into our own ground, objects and buildings.

Used by carve.py when a recipe has a "changes" list. Ops run in order:
  {"flip": "x"|"y"}  {"rotate": 90}  {"heights": {"scale": 1.3, "smooth": 2}}
  {"beach": {"min": 3, "max": 5}}  {"town": {"buildings": 13}}
  {"land_remap": "remaps/ground.json"}  {"statics": "strip"}
  {"place": [{"scatter": "tree", "on": ["forest"], "density": 0.12}, ...]}
A piece is done when no original static is left and every tile and item id has our art (validate()).
"""
import json
import math
import os
import random
from collections import Counter

from overview import COLORS, KINDS, write_png

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "..", "worldart")
SCALE = 4
KNOWN_BAD = ("unknown", "floor")  # ground kinds with no meaning once the original buildings are stripped

TREES = [(0x0CD6, 0x0CD7), (0x0CD8, 0x0CD9), (0x0CDA, 0x0CDB), (0x0CDD, 0x0CDE), (0x0CE0, 0x0CE1), (0x0CE3, 0x0CE4)]
SCATTER = {
    "tree": TREES,
    "willow": [(0x0CE6, 0x0CE7)],
    "grass": [(0x0CAC,), (0x0CAD,), (0x0CAE,), (0x0CB0,), (0x0CB1,)],
    "flower": [(0x0C37,), (0x0C38,), (0x0C45,), (0x0C46,), (0x0C4E,)],
    "fern": [(0x0CA2,), (0x0CA3,), (0x0CA4,)],
    "mushroom": [(0x0D0C,), (0x0D0D,), (0x0D0E,)],
    "rock": [(0x1363,), (0x1364,), (0x1365,), (0x1366,)],
    "log": [(0x0CF3,), (0x0CF4,)],
    "palm": [(0x0C99,), (0x0C9A,), (0x0C9B,)],
}
HEAVY = ("tree", "willow", "rock", "log", "palm")  # keep off roads, the green and building plots
BUILDING = {"floor": 0x0406, "wallX": 0x0006, "wallY": 0x0007, "corner": 0x0008, "door": 0x06A5,
            "roofs": [0x05A4, 0x05C3], "roofZ": 20}
BUILDING_SIZES = [(7, 6), (6, 5), (8, 6), (7, 5), (9, 7), (6, 6), (8, 7)]
BUILDING_IDS = {BUILDING["wallX"], BUILDING["wallY"], BUILDING["corner"], BUILDING["door"], *BUILDING["roofs"]}


class Piece:
    def __init__(self, rows, statics, kind_of_tile, name):
        self.name = name
        self.h, self.w = len(rows), len(rows[0])
        self.kind = [[kind_of_tile(tile) for tile, _z in row] for row in rows]
        self.z = [[z for _tile, z in row] for row in rows]
        self.statics = [(tile, x, y, z, hue, "orig") for tile, x, y, z, hue in statics]
        self.override = {}
        self.markers = {}
        self.plots = set()   # building footprints plus a one-tile margin
        self.green = set()
        self.rng = random.Random(name)
        self.remapped = False

    def inside(self, x, y):
        return 0 <= x < self.w and 0 <= y < self.h

    def neighbours(self, x, y, radius=1):
        for dy in range(-radius, radius + 1):
            for dx in range(-radius, radius + 1):
                if (dx or dy) and self.inside(x + dx, y + dy):
                    yield x + dx, y + dy


def resolve_kinds(p):
    """Replace 'unknown' and 'floor' ground (roads of odd tiles, floors of removed buildings) by what surrounds them."""
    todo = {(x, y) for y in range(p.h) for x in range(p.w) if p.kind[y][x] in KNOWN_BAD}
    for radius in range(1, 12):
        if not todo:
            break
        found = {}
        for x, y in todo:
            votes = Counter(p.kind[ny][nx] for nx, ny in p.neighbours(x, y, radius) if p.kind[ny][nx] not in KNOWN_BAD)
            if votes:
                found[(x, y)] = votes.most_common(1)[0][0]
        for (x, y), kind in found.items():
            p.kind[y][x] = kind
        todo -= set(found)
    for x, y in todo:
        p.kind[y][x] = "dirt"


def _grid_map(p, fn):
    """Apply a coordinate mapping (x, y, w, h) -> (nx, ny, nw, nh) to every layer."""
    nw, nh = fn(0, 0, p.w, p.h)[2:]
    kind = [[None] * nw for _ in range(nh)]
    z = [[0] * nw for _ in range(nh)]
    for y in range(p.h):
        for x in range(p.w):
            nx, ny, _, _ = fn(x, y, p.w, p.h)
            kind[ny][nx], z[ny][nx] = p.kind[y][x], p.z[y][x]
    p.statics = [(t, *fn(x, y, p.w, p.h)[:2], zz, hue, o) for t, x, y, zz, hue, o in p.statics]
    p.kind, p.z, p.w, p.h = kind, z, nw, nh


def op_flip(p, axis):
    if axis == "x":
        _grid_map(p, lambda x, y, w, h: (w - 1 - x, y, w, h))
    else:
        _grid_map(p, lambda x, y, w, h: (x, h - 1 - y, w, h))


def op_rotate(p, degrees):
    for _ in range((degrees // 90) % 4):
        _grid_map(p, lambda x, y, w, h: (h - 1 - y, x, h, w))


def op_heights(p, cfg):
    scale, smooth = cfg.get("scale", 1.0), cfg.get("smooth", 0)
    land = [p.z[y][x] for y in range(p.h) for x in range(p.w) if p.kind[y][x] != "water"]
    mid = sorted(land)[len(land) // 2]
    for _ in range(smooth):
        out = [row[:] for row in p.z]
        for y in range(p.h):
            for x in range(p.w):
                if p.kind[y][x] != "water":
                    near = [p.z[ny][nx] for nx, ny in p.neighbours(x, y) if p.kind[ny][nx] != "water"] + [p.z[y][x]]
                    out[y][x] = round(sum(near) / len(near))
        p.z = out
    for y in range(p.h):
        for x in range(p.w):
            if p.kind[y][x] != "water":
                p.z[y][x] = max(-100, min(100, round(mid + (p.z[y][x] - mid) * scale)))


def distance_to_water(p, limit):
    dist = {}
    frontier = [(x, y) for y in range(p.h) for x in range(p.w) if p.kind[y][x] == "water"]
    for item in frontier:
        dist[item] = 0
    for step in range(1, limit + 1):
        nxt = []
        for x, y in frontier:
            for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if p.inside(nx, ny) and (nx, ny) not in dist:
                    dist[(nx, ny)] = step
                    nxt.append((nx, ny))
        frontier = nxt
    return dist


def op_beach(p, cfg):
    low, high = cfg.get("min", 3), cfg.get("max", 5)
    dist = distance_to_water(p, high)
    beach = set()
    for (x, y), d in dist.items():
        if d == 0:
            continue
        swing = (math.sin(x * 0.21) + math.sin(y * 0.17) + 2) / 4  # slow variation along the shore
        if d <= low + int(swing * (high - low + 0.999)):
            p.kind[y][x] = "beach"
            beach.add((x, y))
    best, best_water = None, -1
    for x, y in beach:
        if dist[(x, y)] != 1:
            continue
        water = [(nx, ny) for nx, ny in p.neighbours(x, y, 9) if p.kind[ny][nx] == "water"]
        if len(water) > best_water:
            best, best_water = (x, y, water), len(water)
    if best:
        x, y, water = best
        wx, wy = sum(a for a, _ in water) / len(water), sum(b for _, b in water) / len(water)
        p.markers["dock"] = [x, y, "east" if abs(wx - x) > abs(wy - y) and wx > x else
                             "west" if abs(wx - x) > abs(wy - y) else "south" if wy > y else "north"]


def _road(p):
    """The largest connected patch of dirt: the roads (loose dirt patches are ignored)."""
    seen, best = set(), []
    for y in range(p.h):
        for x in range(p.w):
            if p.kind[y][x] != "dirt" or (x, y) in seen:
                continue
            patch, stack = [], [(x, y)]
            seen.add((x, y))
            while stack:
                cx, cy = stack.pop()
                patch.append((cx, cy))
                for nx, ny in p.neighbours(cx, cy):
                    if p.kind[ny][nx] == "dirt" and (nx, ny) not in seen:
                        seen.add((nx, ny))
                        stack.append((nx, ny))
            if len(patch) > len(best):
                best = patch
    return set(best)


def _build(p, bx, by, w, h, index):
    z = p.z[by][bx]
    for x in range(bx, bx + w):
        for y in range(by, by + h):
            p.override[(x, y)] = BUILDING["floor"]
            p.statics.append((BUILDING["roofs"][index % len(BUILDING["roofs"])], x, y, z + BUILDING["roofZ"], 0, "town"))
            edge_x, edge_y = x in (bx, bx + w - 1), y in (by, by + h - 1)
            if edge_x and edge_y:
                piece = BUILDING["corner"]
            elif y == by + h - 1 and x == bx + w // 2:
                piece = BUILDING["door"]
            elif edge_y:
                piece = BUILDING["wallX"]
            elif edge_x:
                piece = BUILDING["wallY"]
            else:
                continue
            p.statics.append((piece, x, y, z, 0, "town"))


def op_town(p, cfg):
    road = _road(p)
    if not road:
        raise ValueError(f"{p.name}: no road to build a town around")
    cx, cy = max(road, key=lambda t: sum(1 for dx in range(-7, 8) for dy in range(-7, 8) if (t[0] + dx, t[1] + dy) in road))
    p.markers["center"] = [cx, cy]
    reach, blend = cfg.get("flatten", 34), 12
    flat = sorted(p.z[y][x] for y in range(p.h) for x in range(p.w)
                  if p.kind[y][x] != "water" and math.hypot(x - cx, y - cy) <= reach)
    base = flat[len(flat) // 2]
    for y in range(p.h):
        for x in range(p.w):
            d = math.hypot(x - cx, y - cy)
            if p.kind[y][x] == "water" or d >= reach + blend:
                continue
            p.z[y][x] = base if d <= reach else round(base + (p.z[y][x] - base) * (d - reach) / blend)
    for x, y in list(road):
        if max(abs(x - cx), abs(y - cy)) <= cfg.get("plaza", 3):
            p.override[(x, y)] = None  # paved later, once the ground tiles are chosen
    gw, gh = 13, 9
    spots = [(abs(gx - cx + gw // 2) + abs(gy - cy + gh // 2), gx, gy)
             for gx in range(cx - 20, cx + 8) for gy in range(cy - 16, cy + 8)
             if all(p.inside(gx + i, gy + j) and (gx + i, gy + j) not in road and p.kind[gy + j][gx + i] != "water"
                    for i in range(gw) for j in range(gh))
             and max(abs(gx + gw // 2 - cx), abs(gy + gh // 2 - cy)) >= 9]
    if spots:
        _d, gx, gy = min(spots)
        for i in range(gw):
            for j in range(gh):
                p.kind[gy + j][gx + i] = "grass"
                p.green.add((gx + i, gy + j))
        p.markers["green"] = [gx, gy, gw, gh]
    streets = {s for s in road | p.green if math.hypot(s[0] - cx, s[1] - cy) <= reach - 4}
    # Every door gets a short cobbled footpath (found by search) to the nearest road or the green.
    parent, frontier = {s: None for s in streets}, list(streets)
    depth = {s: 0 for s in streets}
    for step in range(1, cfg.get("path", 7) + 1):
        nxt = []
        for x, y in frontier:
            for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if (nx, ny) not in parent and p.inside(nx, ny) and p.kind[ny][nx] != "water" \
                        and math.hypot(nx - cx, ny - cy) <= reach - 4:
                    parent[(nx, ny)], depth[(nx, ny)] = (x, y), step
                    nxt.append((nx, ny))
        frontier = nxt
    fronts = sorted(parent, key=lambda s: math.hypot(s[0] - cx, s[1] - cy) + depth[s] * 2 + p.rng.random() * 8)
    built, paths = [], set()
    for sx, sy in fronts:
        if len(built) >= cfg.get("buildings", 13):
            break
        trail, step = [], (sx, sy)
        while step is not None and step not in streets:
            trail.append(step)
            step = parent[step]
        if any(t in p.plots or t in p.green for t in trail):
            continue
        for offset in range(len(BUILDING_SIZES)):
            w, h = BUILDING_SIZES[(len(built) + offset) % len(BUILDING_SIZES)]
            bx, by = sx - w // 2, sy - h
            cells = [(x, y) for x in range(bx, bx + w) for y in range(by, by + h)]
            if all(p.inside(x, y) and p.kind[y][x] != "water" and (x, y) not in road and (x, y) not in p.green
                   and (x, y) not in p.plots and (x, y) not in paths
                   and math.hypot(x - cx, y - cy) <= reach - 2 for x, y in cells):
                _build(p, bx, by, w, h, len(built))
                p.plots.update((x, y) for x in range(bx - 1, bx + w + 1) for y in range(by - 1, by + h + 1)
                               if (x, y) not in paths)
                paths.update(trail)
                built.append([bx, by, w, h])
                break
    for tile in paths:
        p.override[tile] = None  # cobbled, like the plaza
    p.plots |= paths
    p.markers["buildings"] = built


def op_place(p, rules):
    if not p.remapped:
        raise ValueError(f"{p.name}: run land_remap before place")
    taken = {(x, y) for _t, x, y, _z, _h, _o in p.statics}
    road = _road(p)
    near_road = {n for x, y in road for n in [(x, y), *p.neighbours(x, y)]}
    for rule in rules:
        group = SCATTER[rule["scatter"]]
        heavy = rule["scatter"] in HEAVY
        for y in range(p.h):
            for x in range(p.w):
                if p.kind[y][x] not in rule["on"] or p.rng.random() >= rule["density"]:
                    continue
                if (x, y) in taken or (x, y) in p.plots or (heavy and ((x, y) in near_road or (x, y) in p.green)):
                    continue
                for tile in p.rng.choice(group):
                    p.statics.append((tile, x, y, p.z[y][x], 0, "place"))
                taken.add((x, y))


def finish_ground(p, pools):
    p.remapped = True
    p.tiles = [[None] * p.w for _ in range(p.h)]
    for y in range(p.h):
        for x in range(p.w):
            if (x, y) in p.override and p.override[(x, y)] is not None:
                p.tiles[y][x] = p.override[(x, y)]
            elif (x, y) in p.override:
                p.tiles[y][x] = p.rng.choice(pools["floor"])
            else:
                p.tiles[y][x] = p.rng.choice(pools[p.kind[y][x]])


def load_pools(path):
    return {kind: [int(value, 16) for value in values] for kind, values in json.load(open(path)).items() if kind[0] != "_"}


def validate(p):
    """Problems that keep a piece from being 'ours': original items left, or ids we have no art for."""
    problems = []
    left = sum(1 for item in p.statics if item[5] == "orig")
    if left:
        problems.append(f"{left} original statics left")
    missing_land = {t for row in p.tiles for t in row if not os.path.exists(os.path.join(ART, "land", "0x%04X.png" % t))}
    missing_static = {item[0] for item in p.statics if not os.path.exists(os.path.join(ART, "static", "0x%04X.png" % item[0]))}
    if missing_land:
        problems.append("no art for land " + ", ".join(hex(t) for t in sorted(missing_land)))
    if missing_static:
        problems.append("no art for statics " + ", ".join(hex(t) for t in sorted(missing_static)))
    return problems


def write_final(p, out):
    os.makedirs(out, exist_ok=True)
    json.dump([[[p.tiles[y][x], p.z[y][x]] for x in range(p.w)] for y in range(p.h)], open(os.path.join(out, "land.json"), "w"))
    json.dump([[t, x, y, z, hue] for t, x, y, z, hue, _o in p.statics], open(os.path.join(out, "statics.json"), "w"))
    json.dump(p.markers, open(os.path.join(out, "markers.json"), "w"))
    shade = {"beach": "sand"}
    pixels = [[COLORS[shade.get(p.kind[y][x], p.kind[y][x])] for x in range(p.w)] for y in range(p.h)]
    for tile, x, y, _z, _hue, _o in p.statics:
        pixels[y][x] = (200, 20, 30) if tile in BUILDING_IDS else (20, 60, 20)
    image = [[c for colour in row for _ in range(SCALE) for c in colour] for row in pixels for _ in range(SCALE)]
    write_png(os.path.join(out, "preview.png"), p.w * SCALE, p.h * SCALE, image)


def apply_changes(p, changes, base):
    resolve_kinds(p)
    for change in changes:
        if "flip" in change:
            op_flip(p, change["flip"])
        elif "rotate" in change:
            op_rotate(p, change["rotate"])
        elif "heights" in change:
            op_heights(p, change["heights"])
        elif "beach" in change:
            op_beach(p, change["beach"])
        elif "town" in change:
            op_town(p, change["town"])
        elif "land_remap" in change:
            finish_ground(p, load_pools(os.path.join(base, change["land_remap"])))
        elif change.get("statics") == "strip":
            p.statics = []
        elif "place" in change:
            op_place(p, change["place"])
        else:
            raise ValueError(f"unknown change {change}")
