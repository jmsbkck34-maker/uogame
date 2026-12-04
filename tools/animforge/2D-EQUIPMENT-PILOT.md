# 2D pre-class equipment pilot

Body 1998 is an opt-in male test body. The normal pre-class and class models keep their existing mappings. The pilot uses the existing animation frames as pose and occlusion guides, with flatter pixel shading on the body and each equipment layer. All nine models have matching frame paths and the same [72, 82] anchor.

| Body ID | Layer |
| --- | --- |
| 1998 | Base body |
| 1999 | Plate legs |
| 2000 | Plate chest |
| 2001 | Plate arms |
| 2002 | Plate gloves |
| 2003 | Plate helm |
| 2004 | Broadsword |
| 2005 | Double axe |
| 2006 | Heater or metal kite shield |

Build the pack with AnimForge and include the updated player-armor layers.json and weapons3d.json in the patched ClassicUO client. On a development shard, set a staff test character's body to 1998 after login. Test a partial plate set, then a full set. Compare broadsword with shield against double axe. Walk, run and attack in each facing. Inspect missing slots, foot alignment, both hands, shield overlap and mirrored views. The pilot registers plate and these three held shapes. Other gear families have no pilot-specific layers yet. No default body selection is changed.
