# Pre-class bodies: real weapons while walking, running and fighting

**Owner's report (1 Dec 2026):** the pre-class model shows a painted-in short sword whenever the character holds any
weapon and moves - a bow, an axe or a mace all look like that sword. Standing is already right: the client draws the
equipped weapon and shield on clean frames (`player-armor` + `bulwark-equipment`, see `ShardHeldEquipment.cs`).

## What's needed (art, bodies 1072 and 1007)

For each of these actions, in all five facings, frames **without a painted weapon** plus a grip for every frame:

| Action folder (tools/animforge/models/preclass-human*) | Notes |
|---|---|
| `walk_armed`, `run_armed`, `walk_warmode` | the hand that holds the weapon, empty |
| `attack_onehanded`, `attack_twohanded_down`, `attack_twohanded_jab`, `attack_twohanded_wide` | the swing, empty-handed |
| `stand_onehanded`, `stand_twohanded` | as `stand`, if used |
| `attack_bow`, `attack_crossbow` | the drawing pose, no bow |

Per frame, the same data the standing set has: `main` and `off` grip points, `weaponAngle` (counterclockwise, the
held sprite points up with its grip at (32, 45)) and `offBehindBody`. A suggested file: `player-armor/moving.json`,
keyed by body, action, facing and frame number, next to the existing `armor.json`.

Armour layers for these frames can come later; first the weapon-free bodies and grips, so the real weapon shows.

## Client side (Claude does this when the art is in)

`ShardHeldEquipment` already draws standing; it will take the same path for these actions, reading the per-frame grips.
Until then the client uses the unarmed walk and run frames on these bodies even when a weapon is held (no weapon
shows while moving, rather than the wrong one); attacks still show the painted sword.
