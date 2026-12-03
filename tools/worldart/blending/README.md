# How the stock map's environments were blended (for the map helper)

Written 3 Dec 2026 from the art helper's work of 28-29 Nov (commits 89e209aa37, f750b23826, 82b4e75acc,
fa5b73e2fc, 187689139c, e209147a63, c65132b2f8, 05fd489be1, 80471749b9). The scripts here are copies of the
ones that did it. They were run once from temporary folders, so they still have the paths they had then. Read them
for the method; don't expect them to run as they are.

## The key idea: the map wasn't edited, the tiles were

Not one tile of the stock map was moved to blend grass into forest or sand into water. UO's map already puts a
**transition tile** wherever two grounds meet: a tile whose art is half grass, half dirt, cut along a curve. There
are hundreds of them, one for each pair of grounds, corner and direction. The art helper **redrew those transition
tiles** (and the plain ground tiles) so the two halves fade into each other instead of meeting on a hard line. Every
place in the world that uses those tile ids blended at once.

What this means for carving and stitching:

- **Use the right transition tile at every boundary.** If your seam puts a plain grass tile straight next to a
  plain dirt tile, you get a hard edge, because there's no transition tile to do the fade. Where two kinds meet,
  place the transition id for that pair and that direction, the way the stock map does.
- **Our ground art lives under the stock tile ids.** `tools/worldart/land/0x0003.png` is our grass drawn over tile
  id 0x0003. So "our tiles" in a remap means the ids in `WORLD-ART-LIST.md` whose art we've redrawn, not new ids.
- **Water edges are objects, not ground.** The shoreline is made by small edge sprites (statics around
  0x1796-0x17A9) laid over the land where it meets water. Those were redrawn to blend into the water too
  (c65132b2f8, 05fd489be1, 80471749b9). A coast you build needs those edge statics along the waterline, or the
  beach stops on a straight line.

## The files

| File | What it is |
|---|---|
| `transition-map.json` | **The one you'll use most.** Every transition tile id (as a decimal string) -> the two grounds it joins, e.g. `"16": ["furrows", "grass"]`. 747 accepted; `rejected` lists ids that looked like transitions but weren't redrawn. Built from the art, so it covers every pair the stock map uses: dirt/sand 123, dirt/grass 114, grass/sand 71, dirt/forest 42, grass/rock 34, forest/rock 29, and smaller sets for snow, cave, jungle, embankment, furrows, cobblestones, obsidian and acid. |
| `build-transitions.py` | How each transition tile was redrawn. It finds which side of the tile is which ground (a 12x12 colour grid compared with sample tiles of each ground: the `refs` table names them), finds the curve between them, softens that line into a mask (wider for grass/forest and anything with sand), and lays our two ground textures through it. The `ranges` table at the top is the hand-checked list of id ranges per pair. |
| `build-detail.py` | The second pass: small hand-drawn detail on top (grass blades, fallen leaves in forest, pebbles in dirt and rock), seeded per tile id so neighbouring tiles don't repeat the same pattern. Colours per ground are in `palette()`. |
| `analyze-joins.py` | Measured how often each tile sits next to each other tile in the real map, to find the joins that still showed a seam. |
| `forest-blend.py` | Fixed the grass/forest seams specifically (they were the most visible). |
| `redraw-path.py` | The Britain dirt path redrawn to sit in the grass. |
| `preview-map.py` | Renders a patch of map with the new tiles, to check by eye. |

Two data files the scripts read are **not** copied here because they were sampled from the official client
(`terrain-grid.json`: colour grids of every tile; `map-neighbors.json`: neighbour counts from the real map). Rebuild
them from your own install if you need them; never commit them.

## For stitch.py and the carve recipes

1. When you remap ground (grass -> our grass and so on), remap transition tiles too: a grass/dirt transition stays
   a grass/dirt transition, same direction. `transition-map.json` tells you which ids are which pair.
2. When you blend a seam "by kind", don't fade by scattering the two plain grounds. Draw the boundary as a line,
   then put the matching transition tile on each boundary cell (pick by which neighbours are which ground, the way
   UO's own map does). The art does the soft fade.
3. Where land meets water, lay the shoreline edge statics along it.
4. Check a seam with a close render before calling it done: a hard straight line between two grounds means a
   missing transition tile.
