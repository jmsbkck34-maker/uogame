# Player armor layers

This art batch covers the neutral standing frame for pre-class bodies 1072 and 1007. Each body has five facing sets. Each set has separate head, chest, arms, hands and legs sprites in leather, studded leather, chainmail, plate and bone. The existing weapon and shield art is in the adjacent Bulwark equipment pilot.

## ClassicUO integration

- Read armor.json for the sprite path pattern, 144 × 112 canvas, (72, 82) world anchor, and layer order. Each PNG occupies the entire canvas and shares the matching base animation's origin. Composite only the slots the equipped items cover and resolve each equipped piece's material independently. The generic material is the armor family, such as plate or studded leather, regardless of metal or hide hue.
- Use the item graphic or animation ID to map an equipped armor piece to its family and coverage. Respect the existing layer order and hue treatment. When the item has no mapping, leave its slot on the base art. In this pilot, neck pieces and footwear have no separate layers.
- If a closed helmet is equipped, use closedHelmetBasePath instead of the bare standing sprite. Leather uses the bare standing sprite. These bases keep the face and braid from showing through the visor.
- Use the equipped item graphics in ../bulwark-equipment/pilot.json to choose the held weapon or shield. Use the matching body and facing from armor.json for its main and off grips, counterclockwise weaponAngle, and offBehindBody flag. The held art has a grip at (32, 45). Apply mirroring to the composed pose. These coordinates cover neutral standing.
- Scope this asset set to neutral standing on the two documented bodies. Leave the active renderer on its usual path for every other animation group. Other class bodies need their own registration and weapon-free base frames before enabling the layer system on those bodies. Do not bake these sprites into the standard animation MUL as replacements for normal player bodies.

The source PNGs are handoff assets. The current ClassicUO patch does not load this directory. Implement the asset loader and renderer in the test client, then use the pinned build instructions in ../../README.md. Test mixed materials, empty armor slots, main-hand weapons and shields in all five facings.
