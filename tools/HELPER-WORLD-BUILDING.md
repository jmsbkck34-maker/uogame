# World building: start here

> **3 Dec 2026: start with `tools/worldgen/CARVING.md` instead** (carve sections of the current map, then rebuild
> them as ours). The rules and goals below still apply; the milestones there replace 1-3 here.

You are starting the **world building project** for Shardwalker: our own world map, place names and lore, to
replace Britannia and the Ultima names. It is the last big step to a game that is entirely ours (see "Own Game
Plan.md", phase 10). This file is your brief; read `AGENTS.md` first, then this.

Repository: `C:\Users\jmsbl\uo-shard` (GitHub `jmsbkck34-maker/uogame`), branch `shard/custom-features`.
**Run `git pull` before you start and before every push.**

## What the game is today

- A single-player Ultima Online-style game (ModernUO server + our own ClassicUO build), playable alone or hosted
  for friends. Felucca only, Publish 16 rules (LBR expansion).
- Nearly all art, sound and music is already ours (world art, buildings, monsters, interface, 688 sounds, 93
  music tracks). What still comes from EA's files: **the map** (land heights and tiles, the objects placed on it),
  tile data, house designs, the colour table and some item art.
- The map is still Britannia (map0LegacyMUL.uop + statics0/staidx0). `tools/mapforge` only patches five custom
  cave dungeons into an empty corner of a **copy** of it (x 6160-7167, y 3032-4039).
- The story uses Ultima canon for now (the Gem of Immortality and its shards, Mondain, Minax, Exodus, the eight
  virtues, Lord British's Britain). The owner wants it renamed and rewritten into our own world.

## The goal

1. **A world of our own:** a new continent (or islands) designed by us, built only from our own art.
2. **Our own names and lore:** every place, faction and story name a player sees, with a history that fits the
   game's name, *Shardwalker* (a world broken into shards; the player walks between them).
3. **A generator, not hand edits:** a tool that writes the map files from design sources in the repo, so the world
   can be changed and rebuilt at any time (like `tools/mapforge` and `tools/animforge`).

## Hard rules

- **Original only.** Never copy Britannia's layout, coastlines or town plans, and never commit files exported
  from the official client. The generator may *read* EA's files only to learn the file format; its output must be
  built entirely from our design and our art IDs.
- **Never hand-edit `.patch` files or server C# code.** If the server or client needs a change (new coordinates,
  a bigger map, new regions), write it as a request in `client-package/classicuo-patches/requests/<name>.md`.
  The owner's other assistant applies those.
- **Map output stays out of git** (`Distribution/MapData` is ignored). Commit the generator and its design
  sources; the map files are rebuilt from them.
- New tool folders under `tools/` are ignored by git unless listed: `tools/worldgen/` is already allowed.
- Push as you go; a partly finished step is fine. Check with the owner before big design decisions (below).

## Your first milestone (start here)

Do these in order and report after each one. Nothing has to be final; the owner reviews and steers.

### 1. World design document: `tools/worldgen/WORLD-DESIGN.md`

- **Size and shape.** The client and server know Felucca as a 7168 x 4096 facet. Recommended: keep that facet
  size and put our world inside it, with ocean (or void) around it; a smaller playable area is fine and
  quicker to build. Changing the facet size needs server and client changes (write a request if you want it).
- **Regions and biomes**, using the ground art we already have (`tools/worldart/land`, rounds 1-4 of
  `tools/worldart/WORLD-ART-LIST.md`): grassland, forest, jungle, desert, snow, swamp, rock and mountains, lava,
  coast and water.
- **Places:** a starting area for new players (replaces Kaelin's Sanctum by the West Britain Bank), 5-8 towns
  each with a role (a capital with the bank and most shops, a port, a mining town, a mage town...), roads between
  them, the dungeons (fold in the five existing event dungeons), champion and boss sites, shrines.
- A rough map picture (PNG) of the plan.

### 2. Names and lore: `tools/worldgen/LORE.md` and `tools/worldgen/NAMES.csv`

- The world's name and its history in a page: what the shards are, who broke the world, the factions.
- `NAMES.csv`: one row per name a player sees today, `old,new,kind,notes` (towns, dungeons, regions, moongate
  destinations, NPC titles, the story's villains and virtues). The game text lives in `tools/text/` (see
  `TEXT-LIST.md` and `Clilocs.txt`); the story code uses names in `Projects/UOContent/Custom/` (Prologue, Story):
  list where each name appears so it can be changed later.

### 3. A generator proof of concept: `tools/worldgen/`

- A Python tool that builds map files from a design source (for example a height map plus a biome map as PNGs,
  and a JSON list of placed buildings and objects) using **our** art IDs only.
- Reuse `tools/mapforge/uofiles.py` (it already reads and writes the land map and statics formats) and the
  previews in `tools/mapforge/preview.py`. Buildings: `tools/worldart/BUILDINGS-LIST.md` and `BUILDINGS-PLAN.md`
  describe the building and furniture art.
- **First target:** one small test island (about 512 x 512 tiles) generated into an empty part of the facet, with
  a coast, two biomes, a road and a few buildings; a preview PNG; and steps for loading it in a test copy of the
  game (MapData folder + client override, as `Custom Dungeons.md` describes for the dungeons).

### 4. Everything that depends on Britannia's coordinates (a list, not changes)

Write `tools/worldgen/DEPENDENCIES.md`: every place in the repo that uses map coordinates or Britannia places, so
the move to the new world can be planned. At least: `Distribution/Data/Spawns/shared/felucca/*.json` (30 spawner
files), `Distribution/Data/regions.json`, `teleporters.json`, `Data/Locations`, `Data/Decoration`, `signs.cfg`,
moongates, `Distribution/Data/ShardDungeons.json`, and the custom code in `Projects/UOContent/Custom/` (Kaelin's
Sanctum at 7022,3772, the bank hub at 1438,1703, invasion towns, story NPC positions, Kasey's round in Britain,
the talisman shrine at 1440,1695).

## Decisions to ask the owner about (don't guess)

- How big the world should be, and one continent or islands.
- The tone (classic high fantasy, darker, lighter) and how much of UO's feel to keep (moongates, eight virtues).
- Which towns and dungeons matter most to keep in spirit.
- Names: whether any current names stay.

## Useful places

- Owner's docs: `C:\Users\jmsbl\OneDrive\Documents\UO Shard Docs` ("Own Game Plan.md", "Single Player Game.md",
  "Custom Dungeons.md", "UOF Feature Status.md", session notes).
- Map tools: `tools/mapforge` (dungeons.json, mapforge.py, uofiles.py, preview.py, themes.py).
- Art lists: `tools/worldart` (WORLD-ART-LIST.md, BUILDINGS-LIST.md, BUILDINGS-PLAN.md, preview.py).
- Game text: `tools/text`. Game data: `Distribution/Data`.

When you finish a step: push, then write a short report for the owner (what you made, what you need decided).
