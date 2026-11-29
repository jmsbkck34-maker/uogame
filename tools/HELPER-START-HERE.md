# Art jobs: start here

Two art lists are open: monsters and world art. Everything you need is in this file and the two lists it points to.
Branch: `shard/custom-features`. **Run `git pull` before you start and before every push.** Original art only, always.

**Client or server code changes:** never edit `client-package/classicuo-patches/classicuo-shard.patch` (or any `.patch`) by hand. Describe the change in a new file in `client-package/classicuo-patches/requests/` instead; see `AGENTS.md`.

## Work order

Alternate between the two lists:

1. Monsters, round 1 (batch 1, 27 models)
2. World art, round 1 (ground, water, grass, common trees: the biggest visual change)
3. Monsters, round 2
4. World art, round 2
5. Monsters, round 3
6. World art, round 3

Push as you go. A partly finished round is fine; each piece shows up in game on its own.

---

## 1. Monsters

**List:** `tools/animforge/RESKINS-FULL-LIST.md`. Round 1 details (look notes, colour variants) are in `tools/animforge/RESKINS-BATCH1.md`.
Each row gives the folder name, body number, kind (monster or animal) and where it spawns. Only the look changes; stats and AI stay the same.

**Folder:** `tools/animforge/models/<folder>/`, with a `model.json`:

```json
{ "name": "Orc", "body": 1198, "kind": "monster", "anchor": [72, 82] }
```

Use the canvas size your other models use, and keep the feet on the anchor in every frame.

**Directions:** five per action: `down`, `downleft`, `left`, `upleft`, `up`. Frames go in `<action>/<direction>/` as numbered PNGs.

**Actions:**

| Kind | Required actions | Frames (typical) |
|---|---|---|
| monster | `walk`, `stand`, `attack1`, `gethit1`, `die1` | walk 8-10, stand 1-5, attack 6-10, gethit 4-5, die 5-8 |
| monster that casts (marked in the list) | the above plus `cast` | 6-8 |
| animal | `walk`, `run`, `stand`, `attack1`, `gethit`, `die1` | run 6-8, the rest as above |

Optional: `attack2` (a second attack), `fidget1` (idle).

**Colour variants:** wolf and bear are one design each in several colours (listed in the batch 1 file). Draw the design once, then recolour it and save each colour as its own model. A drawn model can't be recoloured in game.

**Skip** anything marked "not needed" (merged or removed creatures).

**Check before pushing**, from `tools/animforge`:

```
python animforge.py check --models models
```

Then update the creature's row in `tools/animforge/MODELS.md` (add it if missing).

---

## 2. World art (terrain and nature)

**List:** `tools/worldart/WORLD-ART-LIST.md`. Each row is a group (grass, forest, cedar tree...) with its art IDs. Every ID is one image.
**Not included:** buildings, walls, roofs, floors and furniture. Those come later, so leave them.

**Ground** (Type `ground` in the list):
- File: `tools/worldart/land/0x0003.png` (the art ID, 4 hex digits).
- A 64×64 square: top-down, seamless (it tiles with itself), fully solid with no transparency.
- The tool turns it into the game's diamond tile and hill texture.
- The IDs in one group are variants of the same ground. Make them blend together and vary the details.

**Objects** (Type `object`):
- File: `tools/worldart/static/0x0CD6.png`.
- The same pixel size as the original piece, in UO's angled view.
- Transparent background with hard edges: every pixel fully clear or fully solid.
- Use UOFiddler (or the checker's `--uo` option) to see each original's size and position.
- **Trees are 2+ pieces:** a trunk ID plus a leaves ID on the same spot. Draw them so they still line up.
- **Animated water:** every frame is its own ID. Draw them all.

**Check before pushing**, from `tools/worldart`:

```
python worldart.py check --uo "C:\Program Files (x86)\Electronic Arts\Ultima Online Classic"
```

It shows progress per round and lists any problems: wrong size, soft edges, an ID that isn't on the list, or a ground piece in the objects folder. `--uo` points at your own UO install, which it only reads (nothing is copied). Without `--uo` it skips the size comparison.

---

## 3. Buildings and furniture (rounds 5-8)

**Plan:** `tools/worldart/BUILDINGS-PLAN.md` (kits, style, technical rules). **List:** `tools/worldart/BUILDINGS-LIST.md` (5,160 pieces with art IDs, by round).
Same folders as the world art (`tools/worldart/static/`, floors in `tools/worldart/land/`); `worldart.py check` covers both lists.
Draw each **kit** (all pieces with the same name, e.g. every `stone wall`) together so corners and joins match.

**See it in place:** after `shardpack.py build`, run

```
cd tools/worldart
python preview.py 1420 1680 24 out.png --uo "C:\Program Files (x86)\Electronic Arts\Ultima Online Classic"
```

It renders that spot of the real map with our art; pieces not done yet are filled from your install, dimmed. For your eyes only: never commit that picture.

---

## Pushing

```
git pull
git add tools/animforge/models tools/animforge/MODELS.md tools/worldart/land tools/worldart/static
git commit -m "Art: <what you added>"
git push
```

Don't commit anything exported from the official game files, only your own art.
