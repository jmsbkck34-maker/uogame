"""Theme decoration for MapForge dungeons.

Every theme is data: floor land tiles, special chambers, walkable clutter and blocking props.
Blocking props are only placed inside caverns, away from tunnels and from each other, and a
reachability pass afterwards removes any prop that would cut part of the dungeon off.
All tile ids below were checked against tiledata (w = walkable, X = blocks movement).
"""
from collections import deque

CAVE = list(range(0x245, 0x24A))
FLAGSTONE = [0x4EB, 0x4EC, 0x4ED, 0x4EE]
MARBLE = [0x486, 0x487, 0x488, 0x489]
SNOW = [0x11A, 0x11B, 0x11C, 0x11D, 0x12E, 0x12F, 0x130, 0x131]
DIRT = list(range(0x71, 0x7D))

BONES = list(range(0xECA, 0xED3))           # w
BONE_PILE = list(range(0x1B09, 0x1B11))     # w
SKULL = list(range(0x1AE0, 0x1AE5))         # w
BLOOD = [0x122A, 0x122B, 0x122C, 0x122D, 0x122E]  # w
WEB = list(range(0x10B8, 0x10C8))           # w
CHAINS = [0x1A07, 0x1A08]                   # w
CANDLE = [0x142C, 0x142D, 0x142E, 0x142F]   # w, light
GOLD = [0xEEE, 0xEEF]                       # w
HAY = [0xF34, 0xF35, 0x1036, 0x1037]        # w
BEDROLL = [0xA55, 0xA56, 0xA57, 0xA58]      # w
MUSHROOMS = list(range(0xD0C, 0xD16))       # w
SNOW_PILE = [0x17BD, 0x17BE, 0x17BF, 0x17C0]  # w
CAMPFIRE = 0xDE3                            # w, light
FIRE_PIT = 0xFAC                            # w
BRAZIER = 0xE31                             # w, light
THRONE = 0xB32                              # w
GLOW_RUNE = [0xE5C, 0xE5D, 0xE5F, 0xE60, 0xE62, 0xE63]  # w
DEBRIS = [0xC2E, 0xC2F, 0xC30]              # w

GRAVESTONE = [0xED4, 0xED5, 0xED6, 0xED7, 0xED8, 0xED9, 0xEDA, 0xEDB, 0xEDC, 0xEDD, 0xEDE]  # X
CANDELABRA = [0xB1D, 0xB1E, 0xB1F]          # X, light
IRON_MAIDEN = [0x1249]                      # X
STALAGMITE = [0x8E0, 0x8E1, 0x8E4, 0x8E5, 0x8E7, 0x8E9, 0x8EA]  # X
LAVA = [0x12EE, 0x12EF, 0x12F0, 0x12F1, 0x12F2]  # X
CRATE = [0xE3C, 0xE3D, 0xE3E, 0xE3F]        # X
BARREL = [0xE77, 0xFAE]                     # X
ROCKS = [0x1363, 0x1364, 0x1365, 0x1366, 0x1368, 0x1369, 0x136B, 0x136C]  # X

ICE_HUE = 0x480
BONE_HUE = 0

# clutter: (tiles, chance per floor tile); props: (tiles, chance per eligible tile, hue)
THEMES = {
    "undead": {
        "floor": CAVE,
        "chamber": {"land": MARBLE + FLAGSTONE, "share": 0.35,
                    "rows": (GRAVESTONE, 4), "props": [(CANDELABRA, 0.004, 0)]},
        "clutter": [(BONES, 0.025), (BONE_PILE, 0.006), (SKULL, 0.006), (BLOOD, 0.01), (WEB, 0.004), (CHAINS, 0.002)],
        "props": [(GRAVESTONE, 0.004, 0), (IRON_MAIDEN, 0.0008, 0), (CANDELABRA, 0.0015, 0)],
        "edge_rocks": (ROCKS, 0.45, 0x3E9),
        "lair": {"centre": THRONE, "ring": BRAZIER, "scatter": BONE_PILE + SKULL + BLOOD},
    },
    "dragons": {
        "floor": CAVE,
        "pools": {"tiles": LAVA, "per_cavern": (2, 4), "radius": (3, 6)},
        "clutter": [(BONES, 0.012), (BONE_PILE, 0.004), (GOLD, 0.004), (DEBRIS, 0.004), (BLOOD, 0.003)],
        "props": [(STALAGMITE, 0.006, 0)],
        "edge_rocks": (ROCKS, 0.5, 0x455),
        "lair": {"centre": THRONE, "ring": BRAZIER, "scatter": GOLD + BONE_PILE},
    },
    "ice": {
        "floor": SNOW,
        "clutter": [(SNOW_PILE, 0.02), (BONES, 0.004), (DEBRIS, 0.003)],
        "props": [(STALAGMITE, 0.007, ICE_HUE), (ROCKS, 0.002, ICE_HUE)],
        "edge_rocks": (ROCKS, 0.5, ICE_HUE),
        "lair": {"centre": THRONE, "ring": BRAZIER, "scatter": SNOW_PILE + BONES},
    },
    "orcs": {
        "floor": CAVE,
        "chamber": {"land": DIRT, "share": 0.5, "camp": True, "props": [(CRATE, 0.006, 0), (BARREL, 0.004, 0)]},
        "clutter": [(BONES, 0.01), (HAY, 0.006), (BLOOD, 0.004), (DEBRIS, 0.004)],
        "props": [(CRATE, 0.0015, 0), (BARREL, 0.001, 0), (STALAGMITE, 0.002, 0)],
        "edge_rocks": (ROCKS, 0.45, 0),
        "lair": {"centre": THRONE, "ring": BRAZIER, "scatter": BONE_PILE + BLOOD + HAY},
    },
    "young": {
        "floor": CAVE,
        "chamber": {"land": DIRT, "share": 0.3, "camp": True, "props": [(CRATE, 0.004, 0)]},
        "clutter": [(MUSHROOMS, 0.02), (WEB, 0.006), (HAY, 0.004), (BONES, 0.004)],
        "props": [(STALAGMITE, 0.003, 0)],
        "edge_rocks": (ROCKS, 0.4, 0),
        "lair": {"centre": THRONE, "ring": BRAZIER, "scatter": MUSHROOMS + BONES},
    },
}


def decorate(rng, theme_name, rooms, floor, room_tiles, entrance, boss, land, add_static):
    """Applies a theme. Returns the number of blocking props kept after the reachability pass."""
    theme = THEMES.get(theme_name) or THEMES["young"]
    tunnels = floor - room_tiles
    blocked = set()           # tiles holding a blocking prop or impassable pool
    props = {}                # (x, y) -> (tile, hue) for blocking statics
    walk = []                 # walkable statics: (x, y, tile, hue)

    def neighbours8(x, y):
        return [(x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy]

    def can_block(x, y, spacing=2):
        if (x, y) not in room_tiles or (x, y) in blocked:
            return False
        if any(n not in floor or n in tunnels for n in neighbours8(x, y)):
            return False
        for dx in range(-spacing, spacing + 1):
            for dy in range(-spacing, spacing + 1):
                if (x + dx, y + dy) in blocked:
                    return False
        return True

    # 1. Floor land.
    for (x, y) in floor:
        land.set(x, y, rng.choice(theme["floor"]), 0)

    room_sets = []
    for r in rooms:
        cx, cy = r.center
        tiles = {(x, y) for (x, y) in room_tiles if r.x <= x < r.x + r.w and r.y <= y < r.y + r.h}
        room_sets.append(tiles)

    special = {entrance, boss}

    # 2. Themed chambers (different floor, rows of props, or camps).
    chamber = theme.get("chamber")
    if chamber:
        for i, tiles in enumerate(room_sets):
            if i in special or rng.random() > chamber["share"]:
                continue
            for (x, y) in tiles:
                land.set(x, y, rng.choice(chamber["land"]), 0)
            cx, cy = rooms[i].center
            if "rows" in chamber:
                stones, step = chamber["rows"]
                for y in range(cy - 12, cy + 13, step):
                    for x in range(cx - 12, cx + 13, 3):
                        if can_block(x, y, 1) and rng.random() < 0.8:
                            props[(x, y)] = (rng.choice(stones), 0)
                            blocked.add((x, y))
            if chamber.get("camp"):
                _camp(rng, cx, cy, floor, walk, props, blocked, can_block)
            for tiles_list, chance, hue in chamber.get("props", []):
                for (x, y) in tiles:
                    if rng.random() < chance and can_block(x, y):
                        props[(x, y)] = (rng.choice(tiles_list), hue)
                        blocked.add((x, y))

    # 3. Pools (lava): impassable blobs well inside caverns.
    pools = theme.get("pools")
    if pools:
        for i, tiles in enumerate(room_sets):
            if i in special:
                continue
            for _ in range(rng.randint(*pools["per_cavern"])):
                seeds = [t for t in tiles if can_block(*t, spacing=3)]
                if not seeds:
                    break
                px, py = rng.choice(seeds)
                rad = rng.randint(*pools["radius"])
                for x in range(px - rad, px + rad + 1):
                    for y in range(py - rad, py + rad + 1):
                        if (x - px) ** 2 + (y - py) ** 2 <= rad * rad and (x, y) in tiles and \
                                all(n in floor and n not in tunnels for n in neighbours8(x, y)):
                            props[(x, y)] = (rng.choice(pools["tiles"]), 0)
                            blocked.add((x, y))

    # 4. Scattered blocking props.
    for tiles_list, chance, hue in theme.get("props", []):
        for (x, y) in room_tiles:
            if rng.random() < chance and can_block(x, y):
                props[(x, y)] = (rng.choice(tiles_list), hue)
                blocked.add((x, y))

    # 5. Entrance camp and boss lair.
    ex, ey = rooms[entrance].center
    _camp(rng, ex + 4, ey + 4, floor, walk, props, blocked, can_block)
    lair = theme["lair"]
    bx, by = rooms[boss].center
    walk.append((bx, by - 3, lair["centre"], 0))
    for dx, dy in ((-5, -5), (5, -5), (-5, 5), (5, 5), (0, -7), (0, 7), (-7, 0), (7, 0)):
        if (bx + dx, by + dy) in floor:
            walk.append((bx + dx, by + dy, lair["ring"], 0))
    for _ in range(40):
        x, y = bx + rng.randint(-9, 9), by + rng.randint(-9, 9)
        if (x, y) in floor:
            walk.append((x, y, rng.choice(lair["scatter"]), 0))
    for _ in range(6):
        x, y = bx + rng.randint(-4, 4), by + rng.randint(-4, 4)
        if (x, y) in floor:
            walk.append((x, y, rng.choice(GLOW_RUNE), 0))

    # 6. Reachability: drop any blocking prop that cuts off floor reachable from the entrance.
    while True:
        start = rooms[entrance].center
        seen = {start}
        queue = deque([start])
        while queue:
            x, y = queue.popleft()
            for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if n in floor and n not in blocked and n not in seen:
                    seen.add(n)
                    queue.append(n)
        unreachable = (floor - blocked) - seen
        if not unreachable:
            break
        removed = False
        for (x, y) in unreachable:
            for n in neighbours8(x, y):
                if n in blocked:
                    blocked.discard(n)
                    props.pop(n, None)
                    removed = True
        if not removed:
            break

    # 7. Walkable clutter (never on blocked tiles), lights in every cavern.
    for tiles_list, chance in theme["clutter"]:
        for (x, y) in floor:
            if (x, y) not in blocked and rng.random() < chance:
                walk.append((x, y, rng.choice(tiles_list), 0))
    for i, r in enumerate(rooms):
        cx, cy = r.center
        for _ in range(5):
            for _try in range(30):
                x = cx + rng.randint(-r.w // 3, r.w // 3)
                y = cy + rng.randint(-r.h // 3, r.h // 3)
                if (x, y) in floor and (x, y) not in blocked:
                    walk.append((x, y, BRAZIER, 0))
                    break

    for (x, y), (tile, hue) in props.items():
        add_static(x, y, tile, 0, hue)
    for x, y, tile, hue in walk:
        if (x, y) not in blocked:
            add_static(x, y, tile, 0, hue)

    # 8. Rocks frame the cave walls on the void just outside the floor.
    rock_tiles, chance, hue = theme["edge_rocks"]
    edge_void = set()
    for (x, y) in floor:
        for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if n not in floor:
                edge_void.add(n)
    for (x, y) in edge_void:
        if rng.random() < chance:
            add_static(x, y, rng.choice(rock_tiles), 0, hue)

    return len(props)


def _camp(rng, cx, cy, floor, walk, props, blocked, can_block):
    """A small camp: fire in the middle, bedrolls around it, a few crates and barrels."""
    if (cx, cy) not in floor:
        return
    walk.append((cx, cy, CAMPFIRE, 0))
    for dx, dy in ((-2, 0), (2, 0), (0, -2), (0, 2)):
        if (cx + dx, cy + dy) in floor:
            walk.append((cx + dx, cy + dy, rng.choice(BEDROLL), 0))
    for dx, dy in ((-4, -3), (4, -3), (-4, 3), (4, 3)):
        x, y = cx + dx, cy + dy
        if can_block(x, y, 1):
            props[(x, y)] = (rng.choice(CRATE + BARREL), 0)
            blocked.add((x, y))
