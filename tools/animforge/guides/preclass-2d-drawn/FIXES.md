# FIX LIST: do this before anything else (owner, 4 Dec 2026)

Rounds 1-3 are merged. **Rounds 4, 5, 6 and 7 are NOT merged** and won't be until these are fixed. The pictures in
`review/` show each problem (figures with the weapon layers on top, plus a simulated blue/red dye).

The work order is **not** complete: after this fix list come round 8 (Mage Robe, Archmage Regalia) and round 9
(spellbook, holy symbol, lantern, totem), then `REDO-LIST.md` section 5.

## 1. Two-handed poses on every figure (man and woman)
Figures: plain, leather, studded, chainmail, plate, robe. Actions: `stand_twohanded`, `attack_twohanded_down`,
`attack_twohanded_wide`, `attack_twohanded_jab` (and any other frame where the old guide figure held something).
- [x] Remove the **painted wooden stick** (it shows next to the staff/axe/spear layer, so the weapon appears twice).
- [x] Draw these frames at the **same size** as the figure's other actions (they're drawn bigger now).
- [x] Clean the **pale fringe** around the figure (man's plate, woman's studded).

## 2. Weapons (man and woman)
- [x] **Axe, mace/hammer, crossbow: to the sword's scale.** Never bigger than the torso: a mace about forearm length,
      the axe about the staff's length, the crossbow about the arm's length.
- [x] **Metal like the sword:** shaded grey steel with the dark outline, never flat light blue.
- [ ] **Held in the hand at the grip in every frame**; nothing floating or sticking out past the hand.
- [x] **Kite shield and buckler visible on the off arm in every armed action** (attacks included), hidden only when
      that arm is turned away from the viewer.
- [x] **Staff drawn in the cast actions** (`cast_area`, `cast_directed`): casters keep it in hand.

## 3. Dye
- [x] **Man's chainmail:** tint the mail and helmet like the woman's, so only the surcoat is pure grey.

## When done
Push to the same branches (`art/drawn-round3` ... `art/drawn-round7`), tick the boxes in this file, and write one line
per fix saying what changed. Then go on to round 8.

## Fix progress

- Wooden sticks: trimmed detected shafts on the plain bodies, male armor and both robes. A side-by-side review still shows traces in some poses.
- Size: capped oversized affected poses against each facing's stand height while retaining the foot placement.
- Pale fringes: darkened bright silhouette-edge pixels in the male Plate set.
- Male Chainmail dye: separated neutral surcoat pixels from blue-tinted mail and helmet across all 1,020 frames. Client dye verification is pending.
- Weapon scale: shortened axe, mace and crossbow around the grip on the male and female layers.
- Metal: replaced the flat pale-blue weapon panels with shaded grey and a dark outline.
- Grips: moved item origins toward the guide's hands. Some casts, swings and mounted grips still need visual alignment checks.
- Shields: added armed attacks to both shields and clipped them behind the far arm. Verify against each live body.
- Casting staff: added item pixels across both casting actions and all five directions on both figures.
- Branch handoff: male round 3 figure fixes b5ddafcac0, male round 4 equipment 8ee1dd528e, male round 5 equipment f0ae0ff404, female round 6 figures ea4274c240, female round 7 equipment c2c729c031.

- Two-handed redraw: replaced the four listed stances and attacks across all five facings. The new poses use each body's standing scale and guide feet positions. The alternate bow, crossbow and mounted poses are being reviewed separately.


## Follow-up on the merged sets

- Sticks: replaced all 1,140 frames in the four specified two-handed actions with empty-hand redraws.
- Scale: fitted those redraws against standing height and the original guide's feet.
- Fringe: cleaned the replacement silhouettes and retained the earlier Plate and Studded edge pass.
- Buckler with mace: placed it on the visible off arm in one-handed stand and attack for both figures; clipped it behind the body from rear facings.
- Integration check: the composited previews pass for the requested pair. The client item mapping and live grip/occlusion still need checking.
