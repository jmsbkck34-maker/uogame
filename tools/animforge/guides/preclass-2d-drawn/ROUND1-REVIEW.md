# Drawn male Plate, sword and kite shield handoff

| Body | Model folder | Contents |
| --- | --- | --- |
| 2020 | preclass-drawn-plate-male | Whole armored body |
| 2024 | preclass-drawn-sword-male | Sword pixels only |
| 2026 | preclass-drawn-kite-male | Kite shield pixels only |

All three match the 1,020 paths in the original drawn male guide, covering 35 actions and five facings on a 144 x 112 canvas with anchor [72, 82]. Item layers use transparent frames on actions where the item is hidden. Existing visible weapon and shield pixels are unchanged from the review.

The full-repository AnimForge check and isolated three-model pack build passed. Enable the body and item mappings in the test client and check grips, occlusion, and mounted poses before deployment. Sword placement uses the original 2D grip data where available. Other grips are estimated.
