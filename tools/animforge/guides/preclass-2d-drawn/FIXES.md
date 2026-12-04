# FIX LIST: do this before anything else (owner, 4 Dec 2026)

Rounds 1-3 are merged. **Rounds 4, 5, 6 and 7 are NOT merged** and won't be until these are fixed. The pictures in
`review/` show each problem (figures with the weapon layers on top, plus a simulated blue/red dye).

The work order is **not** complete: after this fix list come round 8 (Mage Robe, Archmage Regalia) and round 9
(spellbook, holy symbol, lantern, totem), then `REDO-LIST.md` section 5.

## 1. Two-handed poses on every figure (man and woman)
Figures: plain, leather, studded, chainmail, plate, robe. Actions: `stand_twohanded`, `attack_twohanded_down`,
`attack_twohanded_wide`, `attack_twohanded_jab` (and any other frame where the old guide figure held something).
- [ ] Remove the **painted wooden stick** (it shows next to the staff/axe/spear layer, so the weapon appears twice).
- [ ] Draw these frames at the **same size** as the figure's other actions (they're drawn bigger now).
- [ ] Clean the **pale fringe** around the figure (man's plate, woman's studded).

## 2. Weapons (man and woman)
- [ ] **Axe, mace/hammer, crossbow: to the sword's scale.** Never bigger than the torso: a mace about forearm length,
      the axe about the staff's length, the crossbow about the arm's length.
- [ ] **Metal like the sword:** shaded grey steel with the dark outline, never flat light blue.
- [ ] **Held in the hand at the grip in every frame**; nothing floating or sticking out past the hand.
- [ ] **Kite shield and buckler visible on the off arm in every armed action** (attacks included), hidden only when
      that arm is turned away from the viewer.
- [ ] **Staff drawn in the cast actions** (`cast_area`, `cast_directed`): casters keep it in hand.

## 3. Dye
- [ ] **Man's chainmail:** tint the mail and helmet like the woman's, so only the surcoat is pure grey.

## When done
Push to the same branches (`art/drawn-round3` ... `art/drawn-round7`), tick the boxes in this file, and write one line
per fix saying what changed. Then go on to round 8.
