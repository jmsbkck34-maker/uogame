# World building, new direction: carve, then rebuild (owner, 3 Dec 2026)

Read this instead of milestone 1-3 of `tools/HELPER-WORLD-BUILDING.md` for now. A whole world designed from a blank
page was too big a first step. The owner's direction: **carve sections out of the current map and use them as
inspiration**, then reshape them into our own places. Small pieces, each one finished and shown before the next.

Run `git pull` before you start and before every push. Branch `shard/custom-features`.

## What changes from the old brief

- You **may read** the current Britannia map (land and statics) and cut rectangles out of it as starting material.
- What you **commit** is only our own work: the carve tool, the recipes (JSON) that say which rectangle to cut and
  how to change it, the tile remap tables, and notes. **Never commit carved map data, previews of the real map, or
  any file read from the official client.** `tools/worldgen/pieces/` and `tools/worldgen/out/` are git-ignored for
  exactly that; keep carved data there.
- A carved piece is a **sketch, not the result.** Every piece must end up changed: our ground art, our buildings,
  reshaped, combined with others, renamed. Nobody should be able to say "that's Yew".

## The tools you already have

- `tools/mapforge/uofiles.py`: `LandMap(data, "map0legacymul", 7168, 4096)` with `get(x, y)` -> (tile, z) and
  `set(x, y, tile, z)`; `Statics(idx, mul, 4096)` with `block_entries(bx, by)` and `set_block(bx, by, entries)`
  (8 x 8 tile blocks). That's all you need to read and write both layers.
- `tools/mapforge/preview.py` and `closeup.py`: how to write a PNG with no libraries, and how to tell walkable from
  blocking items (`item_flags`).
- `tools/mapforge/mapforge.py`: how the five event dungeons are written into a copy of the map (x 6160-7167,
  y 3032-4039), and the steps to load a test copy (owner's "Custom Dungeons.md").
- Our art: `tools/worldart/WORLD-ART-LIST.md` (land tiles), `BUILDINGS-LIST.md`, `BUILDINGS-PLAN.md`.

## Step 1: an overview you can steer by (one evening)

`tools/worldgen/overview.py`: the whole facet at 1 pixel per 8 x 8 tiles (896 x 512), coloured by ground kind
(water, grass, forest, sand, snow, rock, swamp, lava, dungeon floor) with towns (dense statics) in dark red.
Output to `tools/worldgen/out/overview.png` (ignored, your eyes and the owner's only).

**Show it to the owner** with 10-15 rectangles drawn on it that you think are good material, each with a one-line
reason ("a river valley with a ford", "a cliff coast with coves", "a forest clearing ringed by hills").

## Step 2: the carve tool and the first five pieces

`tools/worldgen/carve.py recipe.json`: cuts the recipe's rectangle out and writes `pieces/<name>/`:
`land.npy` (or JSON) of tile ids and heights, `statics.json` (id, x, y, z, hue per item, relative to the corner),
and `preview.png` (top-down, ground colours plus statics as dots).

The recipe (this is what you commit, in `tools/worldgen/recipes/<name>.json`):

```json
{ "name": "river-ford", "from": [x1, y1, x2, y2], "kind": "wilds",
  "notes": "a slow river, a ford, low hills on both banks: the road to the mining town crosses here" }
```

Start with **five pieces of different kinds**, each 128-256 tiles across:

1. a town site (flat ground, a road through, room for 10-15 buildings)
2. a forest with a clearing
3. a coast (beach, cliffs, a cove that could take a dock)
4. hills or a mountain pass
5. a wetland or desert edge

Report: the five previews side by side, and what each will become.

## Step 3: make each piece ours (the part that matters)

Add a `"changes"` list to the recipe; `carve.py` applies them in order and writes `pieces/<name>/final/`:

- `"flip": "x"` / `"rotate": 90`: turn it so it no longer reads as the original.
- `"heights": {"scale": 1.4, "smooth": 2}`: taller or gentler hills.
- `"land_remap": "remaps/grass-to-ours.json"`: every ground tile id -> one of **our** land tiles (by kind:
  grass, dirt, forest floor, sand...). Build one remap table per ground kind once and reuse it.
- `"statics": "strip"` then `"place": [...]`: remove every placed item and put back our own trees, rocks and
  buildings (from the art lists) where the recipe says, or scatter them by rule
  (`{"scatter": "tree", "on": "forest", "density": 0.25}`).
- `"stamp": "buildings/inn-small.json"`: drop one of our buildings (a JSON of static items, from
  `BUILDINGS-PLAN.md`) at a spot; flatten the ground under it first.

A piece is done when **none of its original items are left** and its ground uses only our tiles.

## Step 4: stitch three pieces into one small region

`tools/worldgen/stitch.py recipes/region-1.json <source MapData folder>`: places finished pieces side by side in an
empty part of the facet, blends the seams (heights eased over 12 tiles, ground tiles dithered by kind, water at a
seam turned to beach), and lays a 2-wide road between the town centre, the forest road and the dock. It reads the
source map and writes a **copy** to `tools/worldgen/out/MapData/` (`map0LegacyMUL.uop`, `staidx0.mul`,
`statics0.mul`), plus `out/region/<name>.png` (top-down) and `out/region/<name>.json` (coordinates to teleport to).

**The area x 6160-7167, y 32-1000 is NOT free** (real statics from y 72 down). `region-1` uses origin 6496, 2824,
which has no statics and only filler land, and sits above the custom dungeons (y 3040+). The script refuses to
write if the area has statics. Pieces stay west to east, equal height; only pieces without walls or fences may be
turned with `"rotate"` (the coast is).

Loading is done by the owner at a deploy, never by the map helper: do not copy anything into `Distribution/MapData`
(that is the live server). The owner's steps for loading custom map files are in `UO Shard Docs\Custom Dungeons.md`
(owner's docs folder, not in the repo). The three files to hand over are in `out/MapData/`; the coordinates to go to
are in `out/region/region-1.json`.

That's the first playable result: one small region of our own, built from reshaped pieces, that the owner can
walk around in game.

## How to report (after every step)

- Push your code and recipes (never the carved data or real-map previews).
- Send the owner 3-6 lines: what you made, one picture, and the one decision you need.
- If a step takes more than one evening without a picture to show, stop and show what you have.

## Decisions to ask the owner about

- Which of the overview's rectangles to carve first (Step 1).
- The name and role of each piece once it's reshaped (Step 3).
- Where the first stitched region goes in the world and what it's for (a starting area? a new town?).
