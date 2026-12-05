# Standing orders for the art helper (owner, 4 Dec 2026)

FIX: brigand-3d `run_armed` (at least downleft frame 4): a thin stray line of pixels above the head. Clean it in every run frame and facing, push to `art/redraw-brigand-3d`, then carry on.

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

## Self-check before each push (do it yourself, no need to ask)

- Every action, facing and frame count of the folder kept; same canvas and anchor; `animforge.py check` passes.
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
