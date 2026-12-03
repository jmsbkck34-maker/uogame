"""Step 1 of CARVING.md: pick good-looking carve candidates from out/grid.json and draw them, numbered, on the overview.

    python tools/worldgen/candidates.py [out folder]

Writes candidates.json (tile rectangles + reasons) and overview-marked.png (2x) into the out folder (git-ignored).
Only the classic continent (x < 5120) is searched; the area beyond it is newer content.
"""
import json
import os
import sys

from overview import COLORS, KINDS, write_png

WINDOW = 24            # blocks (192 tiles)
STRIDE = 4
CLASSIC_BLOCKS = 640   # x < 5120

DIGITS = {
    "0": "111101101101111", "1": "010110010010111", "2": "111001111100111", "3": "111001111001111",
    "4": "101101111001001", "5": "111100111001111", "6": "111100111101111", "7": "111001001001001",
    "8": "111101111101111", "9": "111101111001111",
}


def fractions(grid, bx, by):
    counts = {kind: 0 for kind in KINDS}
    for row in grid[by:by + WINDOW]:
        for value in row[bx:bx + WINDOW]:
            counts[KINDS[value]] += 1
    total = WINDOW * WINDOW
    return {kind: count / total for kind, count in counts.items()}


def centre(grid, bx, by, kind):
    index, inner = KINDS.index(kind), WINDOW // 3
    cells = [grid[y][x] for y in range(by + inner, by + 2 * inner) for x in range(bx + inner, bx + 2 * inner)]
    return cells.count(index) / len(cells)


RULES = [
    ("town site", 3, "flat green ground with an existing village edge: room for a road and 10-15 buildings",
     lambda f, c: f["grass"] + f["forest"] + f["town"] > 0.85 and f["water"] == 0 and 0.03 < f["town"] < 0.2 and f["grass"] > 0.3
     and f["grass"]),
    ("forest clearing", 3, "dense forest with an open meadow in the middle",
     lambda f, c: f["forest"] > 0.5 and f["town"] == 0 and f["water"] == 0 and c("grass") > 0.55 and f["forest"] + c("grass")),
    ("coast with a cove", 3, "sea on one side, land the other: a beach, an inlet that could take a dock",
     lambda f, c: 0.2 < f["water"] < 0.5 and f["town"] == 0 and f["sand"] + f["grass"] + f["forest"] > 0.4 and f["sand"] + 1 - abs(f["water"] - 0.35)),
    ("hills or mountain pass", 3, "rock ridges with green ground threading between them",
     lambda f, c: f["rock"] > 0.25 and f["town"] == 0 and f["water"] < 0.05 and f["grass"] + f["forest"] > 0.3 and f["rock"] + min(f["grass"], f["forest"])),
    ("wetland or desert edge", 2, "dry sand, dunes or bare ground meeting green land",
     lambda f, c: (f["sand"] + f["dirt"]) > 0.35 and f["town"] == 0 and f["water"] < 0.1 and f["grass"] + f["forest"] > 0.2 and f["sand"] + f["dirt"]),
]


def pick(grid):
    taken, picks = [], []
    for label, count, reason, rule in RULES:
        scored = []
        for by in range(0, len(grid) - WINDOW, STRIDE):
            for bx in range(0, CLASSIC_BLOCKS - WINDOW, STRIDE):
                f = fractions(grid, bx, by)
                if f["dungeon"] or f["unknown"] > 0.1:
                    continue
                score = rule(f, lambda kind: centre(grid, bx, by, kind))
                if score:
                    scored.append((score, bx, by))
        chosen = 0
        for score, bx, by in sorted(scored, reverse=True):
            if chosen < count and all(abs(bx - ox) >= WINDOW or abs(by - oy) >= WINDOW for ox, oy in taken):
                taken.append((bx, by))
                picks.append({"id": len(picks) + 1, "kind": label, "reason": reason,
                              "from": [bx * 8, by * 8, (bx + WINDOW) * 8 - 1, (by + WINDOW) * 8 - 1]})
                chosen += 1
    return picks


def draw_number(pixels, number, x, y):
    for position, char in enumerate(str(number)):
        for index, bit in enumerate(DIGITS[char]):
            if bit == "1":
                px, py = x + position * 4 + index % 3, y + index // 3
                for dx in range(2):
                    for dy in range(2):
                        pixels[py * 2 + dy][px * 2 + dx] = (255, 255, 0)


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "out")
    grid = json.load(open(os.path.join(out, "grid.json")))["rows"]
    picks = pick(grid)
    pixels = [[COLORS[KINDS[value]] for value in row for _ in (0, 1)] for row in grid for _ in (0, 1)]
    for item in picks:
        x1, y1, x2, y2 = (value // 8 for value in item["from"])
        for x in range(x1 * 2, x2 * 2 + 2):
            for y in (y1 * 2, y1 * 2 + 1, y2 * 2, y2 * 2 + 1):
                pixels[y][x] = (255, 255, 0)
        for y in range(y1 * 2, y2 * 2 + 2):
            for x in (x1 * 2, x1 * 2 + 1, x2 * 2, x2 * 2 + 1):
                pixels[y][x] = (255, 255, 0)
        draw_number(pixels, item["id"], x1 + 2, y1 + 2)
    write_png(os.path.join(out, "overview-marked.png"), len(grid[0]) * 2, len(grid) * 2,
              [[channel for colour in row for channel in colour] for row in pixels])
    json.dump(picks, open(os.path.join(out, "candidates.json"), "w"), indent=1)
    recipes = os.path.join(os.path.dirname(os.path.abspath(__file__)), "recipes")
    os.makedirs(recipes, exist_ok=True)
    for item in picks:
        name = "candidate-%02d-%s" % (item["id"], item["kind"].split()[0])
        if not any(f.startswith("candidate-%02d-" % item["id"]) for f in os.listdir(recipes)):
            json.dump({"name": name, "from": item["from"], "kind": item["kind"], "notes": item["reason"]},
                      open(os.path.join(recipes, name + ".json"), "w"), indent=2)
    for item in picks:
        print(item["id"], item["kind"], item["from"])


if __name__ == "__main__":
    main()
