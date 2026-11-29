# Monster Reskins: Batch 1 (art brief)

New art for the 27 most common creatures on Felucca. Only the look changes; stats, AI and loot stay the same. The server is already set up: each creature switches to its new model as soon as that model is pushed and built, so they can arrive one at a time and in any order.

## How to deliver

- Push to the GitHub repo, branch `shard/custom-features`, one folder per model in `tools/animforge/models/<folder>/`. Run `git pull` first.
- `model.json`: `{ "name": "...", "body": <number below>, "kind": "<monster or animal>", "anchor": [72, 82] }`. Use the canvas size your other models use; keep the feet on the anchor in every frame.
- Five directions per action: `down`, `downleft`, `left`, `upleft`, `up`.
- Run `animforge.py check --models models` before pushing. Update the rows in `tools/animforge/MODELS.md` (they're reserved).
- One look per creature, except the wolf and bear, which are one design each in several colours (draw the design once, then recolour). Drawn models can't be recoloured in game, so draw each colour in full.
- Original art only.

## Actions

| Kind | Required actions | Frames (typical) |
|---|---|---|
| **monster** | `walk`, `stand`, `attack1`, `gethit1`, `die1` | walk 8-10, stand 1-5, attack 6-10, gethit 4-5, die 5-8 |
| monster casters | the above plus `cast` | 6-8 |
| **animal** | `walk`, `run`, `stand`, `attack1`, `gethit`, `die1` | run 6-8, others as above |

Optional extras: `attack2` (a second attack), `fidget1` (idle).

## Batch 1

### Monsters (`kind: monster`)

| Folder | Body | Creature | Look notes | Cast? |
|---|---|---|---|---|
| orc | 1198 | Orc | Green-skinned brute, crude armor, club or axe | |
| ettin | 1199 | Ettin | Two-headed giant, about 1.5× human height, club | |
| troll | 1200 | Troll | Hunched, long-armed, grey-green, warty | |
| ogre | 1201 | Ogre | Big and heavy, about 1.7× human height, club | |
| lizardman | 1202 | Lizardman | Scaled reptile warrior with a spear | |
| ratman | 1203 | Ratman | Hunched rat-person with a dagger | |
| headless-one | 1204 | Headless One | Pale humanoid with no head, face on the chest | |
| skeleton | 1205 | Skeleton | Bones with a rusty sword and a broken shield | |
| zombie | 1206 | Zombie | Rotting shambler in rags | |
| ghoul | 1207 | Ghoul | Gaunt grey undead with claws | |
| harpy | 1208 | Harpy | Winged woman-bird with talons | |
| giant-spider | 1209 | Giant Spider | Large dark spider, about wolf-sized | |
| gazer | 1210 | Gazer | Floating eye with eyestalks | Yes |
| gargoyle | 1211 | Gargoyle | Stone-winged demon | |
| corpser | 1212 | Corpser | Carnivorous plant, tentacle vines | |
| reaper | 1213 | Reaper | Evil twisted tree, root-arms | Yes |
| water-elemental | 1214 | Water Elemental | Living wave, translucent blue | Yes |

### Wildlife (`kind: animal`)

| Folder | Body | Creature | Look notes |
|---|---|---|---|
| wolf-grey | 1215 | Wolf, grey | One wolf design in 3 colours (same pose and frames; only the colours differ) |
| wolf-brown | 1216 | Wolf, brown | Same design, brown |
| wolf-reddish | 1225 | Wolf, reddish | Same design, reddish (used by the tougher Dire Wolves) |
| bear-light | 1217 | Bear, light brown | One bear design in 3 colours |
| bear-dark | 1218 | Bear, dark brown | Same design, dark brown |
| bear-black | 1219 | Bear, black | Same design, black |
| cougar | 1220 | Cougar | Tawny big cat |
| panther | 1221 | Panther | Black big cat |
| hind | 1222 | Hind | Doe, no antlers |
| great-hart | 1223 | Great Hart | Stag with large antlers |
| boar | 1224 | Boar | Bristly wild pig with tusks |

The Moss Wolf, Bark Bear and Thorn Drake (1010-1012) are the Shapeshifter's forms, so keep the reskin wolves and bears looking different from them.

## Notes for later batches

- Free body numbers after this batch: 1007-1009, 1013-1025, 1031, 1052, 1059-1061, 1225-1238. Beyond that, AnimForge needs the next free block opened (checked against the official client's tables first).
- The art file has room for about 70 more monster-type and 185 animal-type models after this batch.
