# Standing orders for the art helper (owner, 4 Dec 2026)



FIX: red-solen-worker `die1` (at least downleft frame 3): the top of the abdomen is cut off flat by the canvas edge. Lower or shrink it so the whole body fits in every die1 frame and facing; push to `art/redraw-red-solen-worker`.

**Work straight through this whole list without stopping.** Don't wait for approval, don't ask "may I start the
next one", don't stop to report between items. Finish an item, check it yourself (below), push it, write one line in
the log at the bottom of this file, and **go straight on to the next**. Only stop if you are truly blocked, and then
write the blocker in the log and **move on to the next item** instead of waiting.

The owner and Claude review what you push as it lands. If something needs a fix, it will be added to the top of this
file as a `FIX:` line: check this file (git pull) each time you finish an item and do any `FIX:` lines first.

## The queue (in order)

| # | What | Body | Folder (redraw in place) | Notes |
|---|---|---|---|---|
| 1 | Brigand | 1956 | `brigand-3d` | design already approved |
| 2 | Hired fighter | 1960 | `hired-fighter-3d` | |
| 3 | Paladin hireling | 1894 | `paladin-3d` | |
| 4 | Ranger / archer hireling | 1895 | `erika-3d` | |
| 5 | Protector | 1961 | `protector-3d` | |
| 6 | Cursed | 1957 | `cursed-3d` | |
| 7 | Savage | 1958 | `savage-3d` | savage riders use it too |
| 8 | Savage shaman | 1959 | `savage-shaman-3d` | **blue** war paint |
| 9 | Evil Mage Lord | 1892 | `vampire-3d` | |
| 10 | Brute | 1885 | `brute-3d` | orc warlord and other brute bosses |
| 11 | Winter Tyrant (boss) | 1897 | `boss-winter-tyrant-3d` | boss scale |
| 12 | Crypt Queen (boss) | 1898 | `boss-crypt-queen-3d` | boss scale |
| 13 | Bone King (boss) | 1899 | `boss-bone-king-3d` | boss scale |
| 14 | Daemon Prince (boss) | 1955 | `boss-daemon-prince-3d` | boss scale, grander than the Balron |
| 15 | Hydra | 1787 | `hydra` | a many-headed swamp serpent, deep teal, big as a dragon |
| 16 | Giant Toad | 1374 | `giant-toad` | warty olive toad, big |
| 17 | Bull Frog | 1366 | `bull-frog` | smaller, bright green |
| 18 | Red Solen Worker | **1815** (new) | `red-solen-worker` (new folder) | the black solen worker's poses and frame counts, redrawn rust-red; copy `black-solen-worker/model.json` with name "Red Solen Worker", body 1815 |

Descriptions for 1–14 are in `REDO-LIST.md` section 5. Each is drawn **by hand in your monster style**, like the town
guard: use the current frames only for pose and timing; never trace or recolour 3D renders.

## How much to draw: only each character's own actions (owner, 4 Dec)

NPCs and bosses are drawn like the townsfolk and monsters (~200-255 frames), **not** the player's full 30-35 actions.
The guard and brigand are already full; leave them. For items 2-14, in the character's folder:

1. **Draw only these actions** (all five facings, the folder's frame count for each):
   `stand`, `walk_armed`, `run_armed`, `walk_warmode`, `gethit`, `die1`, `fidget1`, plus the character's own attacks
   from the table below.
2. **Delete every other action folder** in that model folder (the old 3D frames must not stay). AnimForge borrows the
   missing ones automatically (e.g. `die2` from `die1`, `attack_unarmed1` from `attack_onehanded`).

| # | Character | Its own attacks (draw these too) |
|---|---|---|
| 2 | Hired fighter | `attack_onehanded` |
| 3 | Paladin | `attack_onehanded` |
| 4 | Ranger / archer | `attack_bow`, `attack_onehanded` |
| 5 | Protector | `attack_onehanded` |
| 6 | Cursed | `attack_onehanded` |
| 7 | Savage | `attack_onehanded`, plus riding: `onmount_ride_slow`, `onmount_ride_fast`, `onmount_attack` |
| 8 | Savage shaman | `attack_onehanded`, `cast_directed` |
| 9 | Evil Mage Lord | `attack_onehanded`, `cast_directed`, `cast_area` |
| 10 | Brute | `attack_twohanded_down`, `attack_twohanded_wide` |
| 11 | Winter Tyrant | `attack_onehanded`, `attack_twohanded_down` |
| 12 | Crypt Queen | `attack_onehanded`, `cast_directed`, `cast_area` |
| 13 | Bone King | `attack_onehanded`, `attack_twohanded_down` |
| 14 | Daemon Prince | `attack_onehanded`, `attack_twohanded_down`, `cast_area` |

Items 15-18 (Hydra, Giant Toad, Bull Frog, Red Solen Worker) are monsters: draw exactly the actions their folder has
now (about 6, ~200 frames); nothing to delete.

## Self-check before each push (do it yourself, no need to ask)

- The actions above (and only those) in every facing, with the folder's frame counts; same canvas and anchor;
  `animforge.py check` passes and reports the rest as borrowed.
- Walk and run: **8 distinct frames** per facing.
- Weapons held in the hand in every frame; size in proportion to the body (never bigger than the torso unless it's a
  boss's signature weapon).
- Metal shaded grey with the dark outline; strong colour; readable at game size.
- No pale fringe around the figure; no leftover pixels from the old art.

## Pushing

- One branch per item: `art/redraw-<folder>` (e.g. `art/redraw-hired-fighter-3d`), pushed when that item is
  **complete** (not partial), with a small preview image in `tools/animforge/guides/`.
- Mark the item `done` in `REDO-LIST.md` (for 1–14) in the same push.
- Add one line to the log below: date, item, branch, commit.

## Not on this list (don't start)

Riding (mounted) ostards, large paperdoll pictures, grey plain-figure clothes: the owner hasn't decided.

## Log

- 4 Dec: town guard (1888) done, merged.
- 4 Dec: brigand (1956) done, art/redraw-brigand-3d, 588f188727.
- 4 Dec: brigand (1956) armed run cleanup, art/redraw-brigand-3d, 65621d25c0.
- 4 Dec: hired fighter (1960) done, art/redraw-hired-fighter-3d, 820d1ae097.
- 4 Dec: paladin (1894) done, art/redraw-paladin-3d, 602c965f5e.
- 4 Dec: ranger (1895) done, art/redraw-erika-3d, 6661b26249.
- 5 Dec: Protector (1961) done, art/redraw-protector-3d, 45b0f7519c.
- 5 Dec: Cursed wanderer (1957) done, art/redraw-cursed-3d, dae05940c7.
- 5 Dec: Savage (1958) done, art/redraw-savage-3d, 4ebc6dacb2.
- 5 Dec: Savage shaman (1959) done, art/redraw-savage-shaman-3d, d601c30571.
- 5 Dec: Evil Mage Lord (1892) done, art/redraw-vampire-3d, a91a593a11.
- 5 Dec: Brute (1885) done, art/redraw-brute-3d, 30b532616b.
- 5 Dec: Winter Tyrant (1897) done, art/redraw-boss-winter-tyrant-3d, 4a176bec18.
- 5 Dec: Crypt Queen (1898) done, art/redraw-boss-crypt-queen-3d, ba91d56a45.
- 5 Dec: Bone King (1899) done, art/redraw-boss-bone-king-3d, cc5270cc23.
- 5 Dec: Daemon Prince (1955) done, art/redraw-boss-daemon-prince-3d, eab2963145.
- 5 Dec: Hydra (1787) done, art/redraw-hydra, 62865fa72e.
- 5 Dec: Savage (1958) attack fringe fix, art/redraw-savage-3d, 1512628604.
- 5 Dec: Giant Toad (1374) done, art/redraw-giant-toad, 84146cfe44.
- 5 Dec: Bull Frog (1366) done, art/redraw-bull-frog, 8fcf1b869f.
- 5 Dec: Red Solen Worker (1815) done, art/redraw-red-solen-worker, 806a84277d.
