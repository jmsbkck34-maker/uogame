# Buildings and furniture: plan

The next big art job after the world (ground and nature, done). Goal: every building, floor, door, piece of
furniture and decoration on Felucca drawn by us, in the same style as the new world art.

The list with every art ID: `BUILDINGS-LIST.md` (rounds 5-8). Progress: `worldart.py check`.

## Size of the job

| Round | What | Pieces |
|---|---|---|
| 5 | **Building shells:** floors (ground and object), stairs, banisters, walls, roofs, chimneys | 1,522 |
| 6 | **Openings and furniture:** doors (open and closed), windows, fences, gates, tables, chairs, beds, chests, shelves, counters, lights and fires (every animation frame) | 893 |
| 7 | **Details:** decor (rugs, banners, signs, statues, books), small items (tableware, food, gems, cloth), ships and docks, dungeon dressing (bones, webs, coffins, cages) | 1,430 |
| 8 | **Everything else:** rarer pieces, mostly one-offs | 1,295 |
| | **Total** | **5,140** |

Counted from the real map: building pieces placed in the map itself, plus everything placed by the
decoration files (doors, signs, bookcases, furniture). Floors are ~133,000 map cells; walls and roofs
about 260,000 placements; furniture and decor another ~60,000.

Not in this list (later lists): items you carry (weapons, armor, clothing, tools and their paperdoll
art), the rest of the interface, sounds and music. Player houses reuse these same wall, roof and floor
pieces, so they're covered automatically.

## Kits: draw by material, not piece by piece

Every row in the list is one **kit**: all pieces with the same name are one material, for example every
`stone wall` piece (straight walls facing south and east, corners, ends, wall-with-window, arches).
Draw a whole kit in one sitting from one master texture, so every corner, end and join matches. Start a
kit by drawing its plain straight piece, then build the corners and specials from it.

The biggest kits (Round 5): wooden floor, marble floor, brick floor, stone wall, wooden shingles,
thatch roof, stone roof, dungeon wall, sandstone wall, wooden boards, plaster wall, wooden wall, slate
roof, log wall. These alone cover most of every town.

## Style

- Same look as the world art: same light direction (from the upper left), same saturation, readable at
  game scale. A town should look like it belongs on our ground, not pasted on.
- Each material has one palette across all its pieces (stone wall, stone roof edge and stone stairs read
  as the same stone).
- Pieces the game recolours (dyed cloth, painted signs, hued furniture) keep the original's approach:
  if the original is drawn in neutral greys so it can be tinted, ours must be too.

## Technical rules (the checker enforces the first two)

- **Same pixel size as the original** for every object (`worldart.py check --uo ...`). Walls, roof
  slopes and stairs only line up if the size and the drawing position inside the image stay the same.
- Objects: hard-edged transparency. Floors that are ground tiles: 64x64 squares like the world ground.
- **Doors** list both the closed and the open piece; draw both so they swing correctly.
- **Animated pieces** (fires, braziers, lamps, wheels, clocks): every frame is listed; draw all of them.
- Walls come in south-facing and east-facing versions; keep the angle of the original.

## Checking in place

- `python worldart.py check --uo "<your UO folder>"` - sizes, edges and progress per round.
- `python ../shardpack/shardpack.py build --uo "<your UO folder>"` then
  `python preview.py <x> <y> <size> out.png --uo "<your UO folder>"` - renders that spot of the real map
  with our art; pieces not drawn yet are filled from your own install, dimmed, so new and old show side
  by side. Good test spots: Britain bank 1420 1680, Britain west bank 1410 1600, a dungeon entrance.
  The picture is for you only (it contains official art): never commit or share it.

## Work order

Round 5 first (it changes how every town looks), then 6, 7, 8. Keep alternating with the open monster
round and the tree-slice fixes in `WORLD-ART-LIST.md`.
