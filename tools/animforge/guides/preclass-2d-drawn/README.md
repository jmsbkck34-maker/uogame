# Drawn starting figure: armour sets, robe and weapons (direction from the owner, 4 Dec 2026)

`male/` and `female/` hold the hand-drawn 2D starting figure from before the 3D switch: shirt, trousers and boots,
every action, facing and frame (1,020 frames each). `drawn-vs-3d.png` shows them next to the 3D figure.
`ROUND1-REVIEW.md` is your round 1 hand-off.

## What the owner wants

The game is moving off the 3D starting figure. In its place:

- **Armour is a whole set, one look.** Four sets: Leather, Studded leather, Chainmail and Plate. **No bone.** For each
  set you redraw the **entire figure** wearing that armour, by hand, in your monster style, on the drawn poses in this
  folder. The armour is part of the body: no separate armour pieces.
- **A robed figure** the same way: a full-length robe drawn over the figure.
- **Weapons and shields are separate layers** (only the item's pixels), drawn once per figure on the same poses and
  shared by the plain figure, all four sets and the robe.
- **Never** lay armour over the 3D body, composite or recolour 3D renders, or use `models/armor3d-*`,
  `preclass-human` (now 3D) or the reworked 3D palettes.

Your round 1 (drawn plate man, sword and kite shield) is exactly the look the owner wants: keep that standard.

## Status

| Done | Body |
|---|---|
| Plain drawn man (copied from `male/` by Claude) | 2012 |
| Plate set, man | 2020 |
| Sword layer, man | 2024 |
| Kite shield layer, man | 2026 |

## Still to make, in this order

Show the owner a preview (all five facings: stand, walk, run, one attack) **after every round**, then wait.

| Round | What | Body (man / woman) | Folder (`models/...-male` / `-female`) |
|---|---|---|---|
| 2 | **Robed figure**, man and woman | 2022 / 2023 | `preclass-drawn-robe` |
| 3 | Leather set, man | 2014 | `preclass-drawn-leather` |
| 3 | Studded leather set, man | 2016 | `preclass-drawn-studded` |
| 3 | Chainmail set, man | 2018 | `preclass-drawn-chain` |
| 4 | Staff layer, man | 2028 | `preclass-drawn-staff` |
| 4 | Bow layer, man | 2030 | `preclass-drawn-bow` |
| 4 | Axe layer, man | 2032 | `preclass-drawn-axe` |
| 4 | Small blade layer, man | 2034 | `preclass-drawn-blade` |
| 5 | Mace/hammer layer, man | 2036 | `preclass-drawn-mace` |
| 5 | Crossbow layer, man | 2038 | `preclass-drawn-crossbow` |
| 5 | Spear layer, man | 2040 | `preclass-drawn-spear` |
| 5 | Buckler (round shield) layer, man | 2042 | `preclass-drawn-buckler` |
| 6 | Leather, Studded, Chainmail, Plate sets, woman | 2015, 2017, 2019, 2021 | as above, `-female` |
| 7 | All ten weapon and shield layers, woman | 2025, 2027, 2029 ... 2043 (the man's number + 1) | as above, `-female` |

| 8 | **Mage Robe** (caster tier 2: trimmed, layered, sash, runes on the hem), man and woman | 1014 / 1015 | `preclass-drawn-magerobe` |
| 8 | **Archmage Regalia** (caster tier 3: high collar, mantle over the shoulders, glowing trim), man and woman | 1016 / 1017 | `preclass-drawn-regalia` |
| 9 | **Spellbook** off-hand layer (open, held like a shield; Archmage), man and woman | 1018 / 1019 | `preclass-drawn-spellbook` |
| 9 | **Holy symbol / censer** off-hand layer (Cleric), man and woman | 1020 / 1021 | `preclass-drawn-holysymbol` |
| 9 | **Lantern** off-hand layer (Summoner), man and woman | 1022 / 1023 | `preclass-drawn-lantern` |
| 9 | **Bone totem** off-hand layer (Shapeshifter, Beastmaster), man and woman | 1024 / 1025 | `preclass-drawn-totem` |

The plain drawn woman (2013) is copied from `female/` by Claude: no drawing needed. The plain robed figure (round 2)
is caster tier 1, the **Cloth Robe**; rounds 8 add tiers 2 and 3. Off-hand items are layers like the kite shield:
only the item's pixels, only on the moves that hold an off-hand item.

### Which game items each weapon layer covers

| Layer | Items |
|---|---|
| sword | Broadsword, Katana |
| kite shield | Metal Kite Shield, Heater Shield |
| staff | Quarter Staff (and every caster's staff) |
| bow | Bow |
| axe | Double Axe |
| small blade | Dagger, Kryss |
| mace / hammer | Mace, War Hammer |
| crossbow | Crossbow, Heavy Crossbow |
| spear | Spear |
| buckler | Buckler |

## Rules for every model

- **Figures** (sets, robe): every action, facing and frame count of the matching drawn figure (`male/` or `female/`),
  canvas 144 x 112, anchor (72, 82), kind "people".
- **Weapon and shield layers**: only the item's pixels; the actions that hold it (armed stand, `walk_armed`,
  `run_armed`, `walk_warmode`, its own attack(s), `gethit`, `die1`, `die2`, the matching `onmount_*`) plus transparent
  frames for the rest, same canvas and anchor, kind "people". Where the hand or item is behind the body, draw only
  what shows. Grip from the drawn poses, as you did for the sword.
- **Robe**: drawn in greys (light to dark, no colour) so the player's dye colours it; skin, hair, boots and belt keep
  their own colours. Man hood down, woman hood up. Same for the Mage Robe and Archmage Regalia (their trim may keep
  a fixed gold or glow).
- **Dye on armour sets (owner, 4 Dec): players can dye their set.** The game's dye only colours **pure grey** pixels
  (red = green = blue). So in every armour set draw the **cloth parts in pure greys**: the plate's tabard and skirt,
  leather straps and trim, the chainmail's surcoat, sashes and hoods. Everything that must keep its colour (steel,
  leather, mail, skin, hair, boots) must **not** be pure grey: give steel a slight blue or warm tint. Round 1's plate
  has a dark red skirt: redraw that skirt in greys.
- Style: strong colour, the dark outline, shapes readable at game size (helm, shoulders, gauntlets, mail you can see
  at 60 px), as in your monsters and the round 1 plate.
- Run `animforge.py check` before pushing. Push each round to its own branch (`art/drawn-<round>`), with a preview
  image, and tell Claude the commit.

## Not yours to do

- Paperdoll pictures: made automatically from each figure. (A hand-drawn large paperdoll picture per set may come
  later; don't start it.)
- Wiring the bodies into the game, items, shops and crafting: Claude does that.
- Not decided yet, so don't do it: redrawing the plain figures' clothes in greys (so dyed shirts and trousers show).
