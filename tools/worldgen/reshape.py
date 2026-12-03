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
# A wall kit is a run of ids: base = corner chevron, base+1 runs along x, base+2 along y, base+3 = post.
# "win" are the matching window pieces (along x, along y). Checked by rendering, see render.py.
ROOF_FILL = tuple(range(0x057F, 0x0586))
KITS = [
    # Only the slate roof tiles are full diamonds; thatch and red tile are irregular pieces that leave gaps,
    # so every kit uses slate and gets its colour from a hue (1169 tan thatch, 40 red tile).
    {"name": "timber", "base": 0x0006, "win": (0x000E, 0x000F), "roof": ROOF_FILL, "hue": 1169, "floor": 0x0406},
    {"name": "plaster", "base": 0x0127, "win": None, "roof": ROOF_FILL, "hue": 40, "floor": 0x0406},
    {"name": "stone", "base": 0x001A, "win": None, "roof": ROOF_FILL, "hue": 0, "floor": 0x0201},
]
DOORS = (0x06A5, 0x06A6)  # door in a wall running along x, along y
ROOF_Z = 20
# (kind, width, height) of the footprint when the door is on a north or south wall; swapped for east and west doors
SHAPES = [("inn", 9, 7), ("cottage", 6, 5), ("longhouse", 11, 5), ("tworoom", 8, 6), ("cottage", 7, 5),
          ("longhouse", 10, 5), ("tworoom", 9, 6), ("cottage", 6, 6)]
FENCE = {"x": 0x0836, "y": 0x0837, "corner": 0x0835}
PROPS = {"fountain": 0x1224, "lamp": 0x0B20, "sign": 0x0B97, "bench": 0x0B2C, "counter": (0x0B3D, 0x0B3E),
         "crate": 0x0E3C, "barrel": 0x0E77, "hedge": (0x0C8F, 0x0C90), "pot": (0x11CA, 0x11C6), "trough": 0x0B41}
BUILDING_IDS = ({k["base"] + n for k in KITS for n in range(4)} | {n for k in KITS if k["win"] for n in k["win"]}
                | set(DOORS) | {t for k in KITS for t in k["roof"]})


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
    _shore_heights(p)


def _shore_heights(p, reach=10):
    """Flat sea at z 0; land never below it and rising gently from the waterline, so beaches slope into the water."""
    dist = distance_to_water(p, reach)
    for y in range(p.h):
        for x in range(p.w):
            if p.kind[y][x] == "water":
                p.z[y][x] = 0
                continue
            z = max(p.z[y][x], 1)
            d = dist.get((x, y))
            if d is not None and d < reach:
                ramp = 1 + 0.6 * d
                z = ramp + (z - ramp) * d / reach
            p.z[y][x] = round(z)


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


def _door_tile(bx, by, w, h, side):
    return {"s": (bx + w // 2, by + h - 1), "n": (bx + w // 2, by),
            "e": (bx + w - 1, by + h // 2), "w": (bx, by + h // 2)}[side]


def _build(p, bx, by, w, h, kit, shape, side):
    """One building: floor, four walls (with windows), a door on `side`, an inner wall for two-room houses, a roof."""
    z, base = p.z[by][bx], kit["base"]
    door = _door_tile(bx, by, w, h, side)
    for x in range(bx, bx + w):
        for y in range(by, by + h):
            p.override[(x, y)] = kit["floor"]
            p.statics.append((p.rng.choice(kit["roof"]), x, y, z + ROOF_Z, kit["hue"], "town"))
            edge_x, edge_y = x in (bx, bx + w - 1), y in (by, by + h - 1)
            if (x, y) == door:
                piece = DOORS[0 if side in "sn" else 1]
            elif edge_x and edge_y:
                piece = base if (x, y) == (bx + w - 1, by + h - 1) else base + 3
            elif edge_y:
                piece = kit["win"][0] if kit["win"] and (x - bx) % 3 == 1 else base + 1
            elif edge_x:
                piece = kit["win"][1] if kit["win"] and (y - by) % 3 == 1 else base + 2
            elif shape == "tworoom" and x == bx + w // 2 + 1 and y != by + h // 2:
                piece = base + 2
            else:
                continue
            p.statics.append((piece, x, y, z, 0, "town"))
    return door


def _narrow_roads(p, road, center, core):
    """Side roads shrink to 2-3 tiles along their middle; the crossroads core stays wide for the plaza."""
    dist, frontier = {}, []
    for x, y in road:
        if any(p.inside(nx, ny) and (nx, ny) not in road for nx, ny in p.neighbours(x, y)):
            dist[(x, y)] = 1
            frontier.append((x, y))
    while frontier:
        nxt = []
        for x, y in frontier:
            for n in p.neighbours(x, y):
                if n in road and n not in dist:
                    dist[n] = dist[(x, y)] + 1
                    nxt.append(n)
        frontier = nxt
    ridge = [t for t in road if all(dist.get(n, 0) <= dist.get(t, 0) for n in p.neighbours(*t) if n in road)]
    keep = {(x + dx, y + dy) for x, y in ridge for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1))} & road
    cx, cy = center
    keep |= {(x, y) for x, y in road if max(abs(x - cx), abs(y - cy)) <= core}
    for x, y in road - keep:
        votes = Counter(p.kind[ny][nx] for nx, ny in p.neighbours(x, y, 3) if p.kind[ny][nx] not in ("dirt", "water"))
        p.kind[y][x] = votes.most_common(1)[0][0] if votes else "grass"


def _add(p, tile, x, y):
    p.statics.append((tile, x, y, p.z[y][x], 0, "town"))


def _dress_green(p, gx, gy, gw, gh):
    """Cobbled cross, hedge edge, one tree, benches, flower beds and a pot on the village green."""
    mx, my = gx + gw // 2, gy + gh // 2
    for i in range(gw):
        p.override[(gx + i, my)] = None
    for j in range(gh):
        p.override[(mx, gy + j)] = None
    for x in range(gx, gx + gw):
        for y in range(gy, gy + gh):
            if (x in (gx, gx + gw - 1) or y in (gy, gy + gh - 1)) and x != mx and y != my:
                _add(p, p.rng.choice(PROPS["hedge"]), x, y)
    taken = {(gx + 3, gy + 2), (gx + gw - 4, gy + 2), (gx + 3, gy + gh - 3), (gx + gw - 4, gy + gh - 3)}
    for tile in p.rng.choice(TREES):
        _add(p, tile, gx + 3, gy + 2)
    _add(p, PROPS["bench"], gx + gw - 4, gy + 2)
    _add(p, PROPS["bench"], gx + 3, gy + gh - 3)
    _add(p, PROPS["pot"][0], gx + gw - 4, gy + gh - 3)
    for x in range(gx + 1, gx + gw - 1):
        for y in range(gy + 1, gy + gh - 1):
            if x != mx and y != my and (x, y) not in taken and p.rng.random() < 0.45:
                _add(p, p.rng.choice(SCATTER["flower"])[0], x, y)


def _dress_town(p, center, houses, road):
    """Plaza fountain, lamp posts, market stalls, an inn sign and fenced gardens."""
    cx, cy = center
    cells = {(x, y) for bx, by, w, h, *_ in houses for x in range(bx, bx + w) for y in range(by, by + h)}
    used = {(x, y) for _t, x, y, _z, _h, _o in p.statics}

    def free(x, y):
        return p.inside(x, y) and p.kind[y][x] != "water" and (x, y) not in cells and (x, y) not in used

    def put(tile, x, y):
        if free(x, y):
            _add(p, tile, x, y)
            used.add((x, y))
            return True
        return False

    put(PROPS["fountain"], cx, cy)
    for dx, dy in ((4, 4), (-4, 4), (4, -4), (-4, -4)):
        put(PROPS["lamp"], cx + dx, cy + dy)
    put(PROPS["bench"], cx - 2, cy + 2)
    put(PROPS["bench"], cx + 2, cy - 2)
    for ax, ay in ((cx - 3, cy - 3), (cx + 2, cy - 3), (cx - 3, cy + 3)):
        if all(free(x, y) for x, y in ((ax, ay), (ax + 1, ay), (ax, ay - 1), (ax + 2, ay))):
            put(PROPS["counter"][0], ax, ay)
            put(PROPS["counter"][1], ax + 1, ay)
            put(PROPS["crate"], ax, ay - 1)
            put(PROPS["barrel"], ax + 2, ay)
    for index, (bx, by, w, h, shape, side, (sx, sy)) in enumerate(houses):
        px, py = (1, 0) if side in "sn" else (0, 1)
        if shape == "inn":
            put(PROPS["sign"], sx + px, sy + py)
        elif index % 3 == 0:
            put(PROPS["lamp"], sx - px, sy - py)
    gardens = 0
    for bx, by, w, h, shape, _side, _front in houses:
        if gardens >= 3 or shape == "inn":
            continue
        gw, gh = 6, 5
        for gx, gy in ((bx - gw - 1, by), (bx + w + 1, by), (bx, by - gh - 1), (bx, by + h + 1)):
            rect = [(x, y) for x in range(gx - 1, gx + gw + 1) for y in range(gy - 1, gy + gh + 1)]
            if not all(p.inside(x, y) and p.kind[y][x] != "water" and (x, y) not in cells and (x, y) not in road
                       and (x, y) not in p.green and (x, y) not in used for x, y in rect):
                continue
            for x in range(gx, gx + gw):
                for y in range(gy, gy + gh):
                    edge_x, edge_y = x in (gx, gx + gw - 1), y in (gy, gy + gh - 1)
                    if edge_x and edge_y:
                        put(FENCE["corner"], x, y)
                    elif edge_y:
                        put(FENCE["x"], x, y)
                    elif edge_x:
                        put(FENCE["y"], x, y)
                    elif p.rng.random() < 0.55:
                        put(p.rng.choice(SCATTER["flower"])[0], x, y)
            p.plots.update(rect)
            gardens += 1
            break


def op_town(p, cfg):
    road = _road(p)
    if not road:
        raise ValueError(f"{p.name}: no road to build a town around")
    cx, cy = max(road, key=lambda t: sum(1 for dx in range(-7, 8) for dy in range(-7, 8) if (t[0] + dx, t[1] + dy) in road))
    p.markers["center"] = [cx, cy]
    _narrow_roads(p, road, (cx, cy), cfg.get("core", 8))
    road = _road(p)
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
        if max(abs(x - cx), abs(y - cy)) <= cfg.get("plaza", 4):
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
        _dress_green(p, gx, gy, gw, gh)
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
    built, paths, houses = [], set(), []
    sides = list("snew")
    for sx, sy in fronts:
        if len(built) >= cfg.get("buildings", 14):
            break
        trail, step = [], (sx, sy)
        while step is not None and step not in streets:
            trail.append(step)
            step = parent[step]
        if any(t in p.plots or t in p.green for t in trail):
            continue
        p.rng.shuffle(sides)
        placed = False
        for side in sides:
            for offset in range(len(SHAPES)):
                shape, w, h = SHAPES[(len(built) + offset) % len(SHAPES)]
                if side in "ew":
                    w, h = h, w
                bx, by = {"s": (sx - w // 2, sy - h), "n": (sx - w // 2, sy + 1),
                          "e": (sx - w, sy - h // 2), "w": (sx + 1, sy - h // 2)}[side]
                cells = {(x, y) for x in range(bx, bx + w) for y in range(by, by + h)}
                if not any(t in cells for t in trail) and all(
                        p.inside(x, y) and p.kind[y][x] != "water" and (x, y) not in road and (x, y) not in p.green
                        and (x, y) not in p.plots and (x, y) not in paths
                        and math.hypot(x - cx, y - cy) <= reach - 2 for x, y in cells):
                    kit = KITS[(len(built) + (1 if shape == "inn" else 0)) % len(KITS)]
                    _build(p, bx, by, w, h, kit, shape, side)
                    p.plots.update((x, y)                     for x in range(bx - 2, bx + w + 2) for y in range(by - 2, by + h + 2)
                                   if (x, y) not in paths)
                    paths.update(trail)
                    built.append([bx, by, w, h])
                    houses.append((bx, by, w, h, shape, side, (sx, sy)))
                    placed = True
                    break
            if placed:
                break
    for tile in paths:
        p.override[tile] = None  # cobbled, like the plaza
    p.plots |= paths
    p.markers["buildings"] = built
    _dress_town(p, (cx, cy), houses, road)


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


def load_transitions():
    """{"sand": {tile: grass mask}, "dirt": {...}}"""
    data = json.load(open(os.path.join(HERE, "remaps", "transitions.json")))
    return {host: {int(tile, 16): tuple(bits) for tile, bits in data[host].items()} for host in ("sand", "dirt")}


NEIGHBOURS = ((0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1))  # N NE E SE S SW W NW


def plain_ground(tiles, pools, rng):
    """Turn blend tiles back into plain sand or dirt so boundaries can be recomputed."""
    for host, trans in load_transitions().items():
        for row in tiles:
            for x, tile in enumerate(row):
                if tile in trans:
                    row[x] = rng.choice(pools[host])


def autotile(tiles, pools, rng):
    """Sand and dirt that touch grass or forest become the blend tile whose grass sides match the neighbours."""
    green = set(pools["grass"]) | set(pools["forest"])
    h, w = len(tiles), len(tiles[0])
    chosen = {}
    for host, trans in load_transitions().items():
        pure = set(pools[host])
        for y in range(h):
            for x in range(w):
                if tiles[y][x] not in pure:
                    continue
                want = tuple(1 if 0 <= x + dx < w and 0 <= y + dy < h and tiles[y + dy][x + dx] in green else 0
                             for dx, dy in NEIGHBOURS)
                if not any(want):
                    continue
                scored = sorted((sum(a != b for a, b in zip(bits, want)), tile) for tile, bits in trans.items())
                if scored[0][0] <= 2:
                    chosen[(x, y)] = rng.choice([t for score, t in scored if score == scored[0][0]])
    for (x, y), tile in chosen.items():
        tiles[y][x] = tile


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
    autotile(p.tiles, pools, p.rng)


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
