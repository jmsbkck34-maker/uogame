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
