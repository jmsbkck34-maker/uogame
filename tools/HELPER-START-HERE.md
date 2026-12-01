# Art jobs: start here

The world, buildings and monster lists are **finished**. The open list now is **game art**: spell effects first,
then the interface, then gear and items (section 4). Everything you need is in this file and the lists it points to.
Branch: `shard/custom-features`. **Run `git pull` before you start and before every push.** Original art only, always.

**Client or server code changes:** never edit `client-package/classicuo-patches/classicuo-shard.patch` (or any `.patch`) by hand. Describe the change in a new file in `client-package/classicuo-patches/requests/` instead; see `AGENTS.md`.

## Work order

Done: monsters rounds 1-3, world rounds 1-4, buildings and furniture rounds 5-9.

**First, before anything else: the creature redo list, `tools/animforge/REDO-LIST.md`.** The owner marked 46
creatures that look like placeholders (the same small robed figure for every lich and mage, one daemon shape
recoloured eleven times, flat two-tone insects, tiny wyrms). Work it top to bottom; the rules are at its top.

**Then the companions' saddled models (section 0 below):** the Warcat, Warhound and Warfowl are done; still
wanted: `warcat-saddled` (1359) and `warhound-saddled` (1362). Then carry on with the list below where you left off.

Then, in this order (section 4, `tools/worldart/GAME-ART-LIST.md`):

1. **Round 10: spell effects** (Magery: fireball, explosion, magic arrow, energy bolt, smoke, the field walls, lightning)
2. **Round 11: other effects** (monster breath and abilities, potions, traps, quest effects)
3. **Round 12: the interface you always see** (status, paperdoll, menus, skills, login)
4. **Round 13: the rest of the interface** (other client windows and every server window)
5. **Round 14: gear**: weapons, armour and shields (`tools/worldart/GEAR-ART-LIST.md`) are **all done
   (168 of 168, approved by the owner): don't redraw them**. Report a fault by file name instead. They were made
   with `tools/gearart` (see its README). Chainmail gloves share leather gloves' paperdoll picture (same ID).
   **Still to do in round 14: clothing and jewelry**, ground and paperdoll, as listed in `GAME-ART-LIST.md`.
6. **Round 15: everything else you carry** (resources, reagents, food, tools, bags, books)

Push as you go. A partly finished round is fine; each piece shows up in game on its own.

---

## 0. Evolved companions (priority)

Players tame a cat, a dog or a chicken as their companion. It levels to 100; up to level 25 it grows 1% bigger per level.
**After level 25 it evolves** into a new form with its own model. These two models are that form:

| Folder | Body | Kind | Evolves from | Look |
|---|---|---|---|---|
| `warcat` | 1352 | animal | the cat (`models/cat`, body 1311) | The cat grown into a huge **armoured war tiger**, a heroic battle mount look: massive tiger build, bold stripes, big paws, a fierce snarl with long fangs. It wears **war gear**: a light battle helm over the brow and nose, and plate barding over the shoulders and chest, strapped on. Proud and powerful, it charges into fights. Original design: don't copy any existing cartoon or toy character (no green-and-yellow tiger with a red saddle and helmet); make the gear our own, in the shard's style. |
| `warhound` | 1358 | animal | the dog (`models/dog`, body 1238) | The Warcat's partner: the dog grown into a huge **armoured war dog**: mastiff-like, broad chest, thick neck, heavy jaw, an old scar on the muzzle. It wears **war gear in the same style as the Warcat's** (they're a matching pair): a battle helm over the brow and nose, a spiked collar, and plate barding over the shoulders and chest. Sturdy and fearless, the guardian that stands between its owner and danger. Original design. |

**It must read as the same animal, grown up.** Keep the cat's and the dog's own style: same view, same lighting,
same palette and level of detail as `models/cat` and `models/dog`, and similar face markings, so a player
recognises their pet in it. Cats are the quick ones (sleek, low, springy); dogs are the tough ones (solid, broad).

**Size:** at level 25 the old model is already drawn at 125%. The evolution has to be a clear step up from that:
make the body about **1.6 times the cat's / the dog's size** in the frame (roughly a big tiger for the Warcat (it can be the biggest of the two),
a war mastiff the size of a dire wolf for the Warhound). Same canvas and anchor as your other animals (`"anchor": [72, 82]`), feet on the
anchor in every frame; use a bigger canvas only if it doesn't fit.

**Coat colours:** players' pets have coat colours (black, white, grey, ginger, cream, and some bright ones). The game
recolours the **whole** model by brightness for those, so: draw the natural look (a striped orange Warcat with
steel-grey gear, a brown Warhound with the same gear) with **strong light and dark contrast** (light belly, darker back, clear shading on the legs), so
the shape still reads in any coat colour. Eyes, fangs and claws get recoloured too; contrast keeps them visible.

**Actions** (kind `animal`): `walk`, `run`, `stand`, `attack1`, `gethit`, `die1` (required), plus `attack2` and
`fidget1` if you have time (a roaring pounce for the Warcat, a charging bite-and-shake for the Warhound; a stretch, a scratch, a
yawn). Five directions as always.

**model.json:**

```json
{ "name": "Warcat", "body": 1352, "kind": "animal", "anchor": [72, 82] }
{ "name": "Warhound", "body": 1358, "kind": "animal", "anchor": [72, 82] }
```

**Then the riding versions (level 50).** From level 50 the player can **ride** their Warcat or Warhound, so each
gets a second model: the same animal wearing a **war saddle** (seat, stirrups, girth strap, matching the helm and
barding). It's shown walking beside the player from level 50, and it's what the player sits on when riding.

| Folder | Body | Kind | What |
|---|---|---|---|
| `warcat-saddled` | 1359 | animal | The Warcat with its war saddle |
| `warhound-saddled` | 1362 | animal | The Warhound with its war saddle |

- Start from your finished Warcat / Warhound frames and add the saddle; same size, canvas and anchor.
- **Saddle height:** the rider is drawn sitting where a horse's saddle is. Put the seat at the **same height above the
  feet as on our horse** (`models/horse`, body 1229), in every frame and direction, so the rider sits on it and not
  in the air or inside it. Compare a horse `walk` frame side by side with yours.
- Leave the seat empty (no rider drawn): the game draws the player on top.
- Actions: `walk`, `run`, `stand` matter most (those show while ridden), plus the usual `attack1`, `gethit`, `die1`.

```json
{ "name": "Warcat (saddled)", "body": 1359, "kind": "animal", "anchor": [72, 82] }
{ "name": "Warhound (saddled)", "body": 1362, "kind": "animal", "anchor": [72, 82] }
```

**Then the Warfowl (new).** Chickens are companions too now, so the chicken gets the same two models:

| Folder | Body | Kind | Evolves from | Look |
|---|---|---|---|---|
| `warfowl` | 1363 | animal | the chicken (`models/chicken`, body 1317) | The chicken grown into a huge **armoured war rooster**, standing about as tall as a pony: thick strong legs with big spurs and talons, a proud high comb and wattle, a full sweeping tail, wings half-spread when it charges. It wears **war gear in the same style as the Warcat and Warhound** (the three are a set): a battle helm over the head and beak (comb sticking out through it), and plate barding over the chest and shoulders. Fierce and a little funny, it struts. Original design: don't copy any existing game's giant bird. |
| `warfowl-saddled` | 1388 | animal | the Warfowl | The Warfowl with its **war saddle** (same rules as the saddled models above: seat at our horse's saddle height, seat left empty). |

- Same size rule: about **1.6 times** the level-25 chicken (which is drawn at 125%), and big enough that a rider fits on the saddled one. Use a bigger canvas only if it doesn't fit; anchor `[72, 82]`, feet on the anchor.
- **Coat colours** work the same way (white, black, grey, cream, ginger, browns): draw the natural look (a red-brown rooster with a red comb and steel-grey gear) with strong light and dark contrast.
- Actions: `walk`, `run`, `stand`, `attack1`, `gethit`, `die1`; `attack2` (a flying spur kick) and `fidget1` (a crow, wings out) if you have time. Five directions as always.

```json
{ "name": "Warfowl", "body": 1363, "kind": "animal", "anchor": [72, 82] }
{ "name": "Warfowl (saddled)", "body": 1388, "kind": "animal", "anchor": [72, 82] }
```

All six rows are already in `tools/animforge/MODELS.md` (reserved): leave them as they are. Check with
`animforge.py check --models models` and push as usual. Once deployed, a companion past level 25 switches to its
new form at the next restart; the owner can test any level with the staff command `[setcomplevel 26`.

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

**Plan:** `tools/worldart/BUILDINGS-PLAN.md` (kits, style, technical rules). **List:** `tools/worldart/BUILDINGS-LIST.md` (5,171 pieces with art IDs, by round).
Same folders as the world art (`tools/worldart/static/`, floors in `tools/worldart/land/`); `worldart.py check` covers both lists.
Draw each **kit** (all pieces with the same name, e.g. every `stone wall`) together so corners and joins match.

**See it in place:** after `shardpack.py build`, run

```
cd tools/worldart
python preview.py 1420 1680 24 out.png --uo "C:\Program Files (x86)\Electronic Arts\Ultima Online Classic"
```

It renders that spot of the real map with our art; pieces not done yet are filled from your install, dimmed. For your eyes only: never commit that picture.

---

## 4. Game art: spell effects, interface, gear and items (rounds 10-15)

**List:** `tools/worldart/GAME-ART-LIST.md`. Same rows as the other lists (group, type, pieces, art IDs) and the same
check: `python worldart.py check --uo "..."` shows rounds 10-15 too.

**Spell effects (rounds 10-11)** are objects: `tools/worldart/static/0xNNNN.png`.
- Every effect is an **animation**: the list gives every frame ID, in order. Draw the whole sequence so it plays smoothly
  (a fireball flies, an explosion bursts and fades, smoke rises and thins).
- Same size as the original frame (`--uo` checks it), transparent background, hard edges.
- The originals are drawn on black and glow in game; make ours bright and readable over any ground, in the shard's palette.
- The field walls (fire, poison, energy, paralyze) are rows of animated pieces: draw each wall's frames as one set.
- The lightning bolt is **interface** art (type `interface`): `tools/shardpack/gumps/0xNNNN.png`.

**Interface (rounds 12-13)**: `tools/shardpack/gumps/0xNNNN.png`.
- Groups are named after the window that uses them (PaperdollGump, PopupMenuGump, RunebookGump...). Draw a window's pieces
  together so it reads as one design.
- Same size as the original (`--uo` checks it). Soft edges are fine here.
- Backgrounds and frames come as **9 pieces** (four corners, four edges, the middle) in a row of IDs. The edges and middle
  are tiled, so they must repeat seamlessly.
- Buttons come in pairs or threes: normal, pressed (and sometimes hover). Keep them the same shape so they don't jump.

**Gear and items (rounds 14-15)**:
- The item as it lies on the ground or in a pack is an **object** (`tools/worldart/static/`).
- Gear also has its **paperdoll picture** (interface, `tools/shardpack/gumps/`): male IDs start at 50000, female at 60000.
  Draw an item and its paperdoll pictures together so they match.
- Many items have a **flipped** version (the same item turned the other way): both are listed; draw both.

**See it in game** after `shardpack.py build`: spell effects in a fight, the interface as soon as you log in.

---

## 5. Sounds (after the art rounds, or alongside them when asked)

The list is `tools/audio/SOUND-LIST.md`: every sound the game plays, most heard first, in rounds
**A** everyday (footsteps, combat, clicks, doors, drops), **B** magic and skills, **C** creature voices (5 per
family: idle, notice, attack, hurt, death; one row per sound), **E** the rest. Each row names the official sound
being replaced and its length, so the new one fits the same moment. Nothing of the official sound is used.

Two ways to make a sound (both go into the pack by `shardpack.py build`):

1. **A recipe** (preferred): `python tools/audio/soundforge.py make <preset> 0xNNNN --seed N` writes
   `tools/audio/recipes/0xNNNN.json` and a WAV in `tools/audio/out/` to listen to. Presets: `soundforge.py presets`
   (footstep, hoofstep, click, page, swing, hit, metal, coins, magic, heal, fizzle, explosion, teleport, door, pour,
   growl, squeak). Then edit the JSON (pitches, lengths, filters, layers; the format is at the top of
   `soundforge.py`) and `soundforge.py render 0xNNNN` to hear it again. Different seeds give variations.
2. **A finished WAV** in `tools/audio/sounds/0xNNNN.wav`: 22,050 Hz, mono, 16-bit. Only your own work or **CC0**
   sounds (Freesound CC0, Kenney, OpenGameArt CC0), and every one gets a line in `tools/audio/CREDITS.md`
   (file, source link, licence). Never anything cut from the official game files.

Creature voices: make one family's 5 sounds together so they sound like the same creature (same base pitch and
timbre: idle soft, notice short, attack sharp, hurt pained, death long and falling). Similar creatures share a
family already. Check before pushing: `python tools/audio/soundforge.py check`.

---

## Pushing

```
git pull
git add tools/animforge/models tools/animforge/MODELS.md tools/worldart/land tools/worldart/static tools/shardpack/gumps tools/audio/recipes tools/audio/sounds tools/audio/CREDITS.md
git commit -m "Art: <what you added>"
git push
```

Don't commit anything exported from the official game files, only your own art.
