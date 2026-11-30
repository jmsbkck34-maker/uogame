# GearArt: paperdoll and ground art for the shard's weapons, armour and shields

Makes the pictures listed in `tools/worldart/GEAR-ART-LIST.md` from art generated with Scenario (`source/`).

- `source/suits/*.jpg`: each armour set drawn on the paperdoll body pose (male and female), plus the female-only
  outfits (bustiers, shorts, skirt, female tops).
- `source/weapons/*.jpg`: the weapons and the three shields, drawn upright.

Steps (Python with Pillow, e.g. `uv run --no-project --with pillow python <script>`):

1. `python measure.py`: reads your own UO install (read only) for where each original piece sits on the paperdoll
   canvas and the body's outline. Writes `local/` (never committed: it comes from EA's files).
2. `python axes.py`: each weapon's tilt and length in the hand (`local/axes.json`).
3. `python build.py`: cuts each suit into its pieces by body region (head, neck, torso, arms, hands, legs), fits
   each weapon and shield into its slot, makes the missing ground pictures, and writes everything to `out/`
   (`gump_0xNNNN.png` for `tools/shardpack/gumps`, `static_0xNNNN.png` for `tools/worldart/static`) with a
   `prev_<suit>.png` preview per set.

Only the placement (position, size, tilt) and the body outline are measured from the originals; every pixel drawn
comes from our own generated art. Chainmail gloves share their paperdoll picture with leather gloves (same ID).
