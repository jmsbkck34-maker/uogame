# Bulwark held equipment pilot

Pull shard/custom-features and use the files in this folder. This pilot targets the male Bulwark, body 1075, in the neutral standing action. The five base sprites remove the painted sword and shield. The 15 held sprites cover each of the shard's 12 standard weapons and all three shields.

## Integration

1. Use the pinned ClassicUO revision and the publish command in ../../README.md. Apply classicuo-shard.patch once. It already contains the standing pre-class equipment trial, so applying the old standalone test patch on top will conflict.
2. Add a client-side override for body 1075 and PeopleAnimationGroup.Stand. Package this directory with the test client. Load pilot.json and the PNGs once and cache their textures. Use the prepared clean standing sprite in place of the normal frame only when the pilot data are loaded. Reuse the current facing and flip conventions, anchor (72, 82), depth, and body scaling. Preserve the normal body path for all other actions and bodies.
3. Read the equipped one- and two-handed item layers on the mobile. Look up item Graphic in equipment.itemGraphics (hex strings). A shield in the two-handed layer uses the off-hand anchor when equipped. A weapon from either item layer uses the main anchor. A two-handed weapon suppresses an off-hand shield in the pilot. Empty hands draw no equipment. For unmapped equipment, fall back to the existing complete standing frame for this pilot.
4. Draw held sprites at their per-facing grip anchors. On the unmirrored PNG, the weapon art points up and is rotated counterclockwise by angle degrees around the shared grip (32, 45). Apply the character's normal horizontal mirror after placing all layers. Draw the shield behind the body when offBehindBody is true. Handle hue and hit testing consistently with the rest of MobileView.
5. Publish the test client and verify empty hands, broadsword with heater shield, and double axe on body 1075 in all directions. Verify item swaps from a second client too. This is client art and rendering work. No server deployment is required for the test if the Bulwark body is already available.

## Scope

These are compile handoff assets for a standing prototype. A renderer and packaging hookup still need implementation. The other states still use the currently shipped animations. Before enabling dynamic gear there, prepare clean body sprites and register a grip position, weapon angle, and layer order for each animation frame. Two-handed combat also needs the supporting hand aligned. Keep those changes together per action to prevent a baked weapon and equipped weapon from being drawn at the same time.
