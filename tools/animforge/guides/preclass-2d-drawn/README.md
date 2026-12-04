# The drawn starting figure: draw the armour sets ON THIS (owner, 4 Dec 2026)

`male/` and `female/` are the hand-drawn 2D starting figure from before the 3D switch (shirt, trousers, boots), with
every action, facing and frame (1,020 frames each). `drawn-vs-3d.png` shows them next to the 3D figure.

## What the owner wants

**Whole new 2D images, drawn like your monsters. Not armour laid over the 3D body, not frames composited or
recoloured from the 3D renders.** For each armour set, redraw the whole figure wearing that armour, using these
drawn frames for the pose of every frame:

| Set | Man | Woman |
|---|---|---|
| Leather | yes | yes |
| Studded leather | yes | yes |
| Chainmail | yes | yes |
| Plate | yes | yes |

Four sets only: **no bone**. Each set is one complete body (armour drawn into the figure, no separate pieces).

## Rules

- Start from `male/` or `female/`: same actions, facings, frame counts, canvas (144 x 112) and anchor (72, 82), so
  every move lines up and the sword/shield grips still fit.
- Draw the armour as part of the figure, in your monster style: strong colour, dark outline, readable shapes at game
  size (helm, shoulders, gauntlets, mail texture you can see at 60 px).
- Don't use anything from `models/armor3d-*`, `preclass-human` (now 3D) or the reworked 3D palettes.
- Put each set in its own model folder, e.g. `models/preclass-drawn-plate-male/` (kind "people"); ask Claude for the
  body numbers.

## First step

**Plate on the man only.** Show the owner stand, walk, run and one attack in all five facings before doing the rest.

## Work order and body numbers (owner, 4 Dec 2026)

Do the rounds in order and show the owner after each. Folder names are fixed so Claude can wire them up.

### Figures (whole bodies, every action of `male/` / `female/`)

| Body (man / woman) | Folder (`models/...-male` / `-female`) | What |
|---|---|---|
| 2012 / 2013 | `preclass-drawn-plain` | the plain drawn figure as it is in this guide (copy it; Claude can do this) |
| 2014 / 2015 | `preclass-drawn-leather` | leather set |
| 2016 / 2017 | `preclass-drawn-studded` | studded leather set |
| 2018 / 2019 | `preclass-drawn-chain` | chainmail set |
| 2020 / 2021 | `preclass-drawn-plate` | plate set |
| 2022 / 2023 | `preclass-drawn-robe` | **robed figure**: a full-length robe over the figure, man hood down, woman hood up (as the current robes). Draw the robe in mid greys (light to dark grey, no colour) so the player's dye colours it; skin, hair, boots and belt keep their own colours |

### Weapons and shields (layers: only the item's pixels, on the drawn poses)

One layer per shape per figure; the plain figure, the four sets and the robe all share it. Actions: armed stand
(`stand_onehanded` or `stand_twohanded`), `walk_armed`, `run_armed`, `walk_warmode`, the item's own attack(s),
`gethit`, `die1`, `die2` and the matching `onmount_*`. Where the hand is behind the body, leave the weapon hidden
behind it (draw only what shows).

| Order | Body (man / woman) | Folder (`models/...-male` / `-female`) | Shape | Game items |
|---|---|---|---|---|
| 1 | 2024 / 2025 | `preclass-drawn-sword` | sword | Broadsword, Katana |
| 2 | 2026 / 2027 | `preclass-drawn-kite` | kite shield | Metal Kite Shield, Heater Shield |
| 3 | 2028 / 2029 | `preclass-drawn-staff` | staff | Quarter Staff (and the casters' staves) |
| 4 | 2030 / 2031 | `preclass-drawn-bow` | bow | Bow |
| 5 | 2032 / 2033 | `preclass-drawn-axe` | axe | Double Axe |
| 6 | 2034 / 2035 | `preclass-drawn-blade` | small blade | Dagger, Kryss |
| 7 | 2036 / 2037 | `preclass-drawn-mace` | mace / hammer | Mace, War Hammer |
| 8 | 2038 / 2039 | `preclass-drawn-crossbow` | crossbow | Crossbow, Heavy Crossbow |
| 9 | 2040 / 2041 | `preclass-drawn-spear` | spear | Spear |
| 10 | 2042 / 2043 | `preclass-drawn-buckler` | round shield | Buckler |

### Rounds

1. **Plate (man) + sword + kite shield (man).** Stop and show the owner.
2. Robed figure (man and woman).
3. Leather, studded, chainmail (man).
4. Staff, bow, axe, small blade (man).
5. Mace, crossbow, spear, buckler (man).
6. Everything again for the woman.
